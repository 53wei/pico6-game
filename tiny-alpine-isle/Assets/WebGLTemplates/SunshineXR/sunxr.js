// The Unity bridge exposes only GL texture handles, a clock switch and one 82-float packet.
// No camera feed, account, network connection or external SDK is used.
(() => {
  "use strict";
  const button = document.querySelector("#xr-button");
  const notice = document.querySelector("#xr-notice");
  const data = new Float32Array(82);
  const viewports = [null, null];
  const sourceFb = [null, null];
  const scale = Math.max(.4, Math.min(1, Number(new URLSearchParams(location.search).get("xrScale")) || .68));
  let gl, findTexture, switchClock, space, layer, width, height;
  let switched = false;

  const api = window.SunshineXRPlatform = {
    data, session:null, pose:false, installed:false,
    connect(context, texture, clock) {
      gl = context;
      findTexture = texture;
      switchClock = clock;
      this.installed = true;
      if (!window.isSecureContext || !navigator.xr || typeof gl.blitFramebuffer !== "function") {
        if (/PICO|VRBrowser/i.test(navigator.userAgent)) {
          notice.hidden = false;
          notice.textContent = !window.isSecureContext ?
            "沉浸模式需要 HTTPS 或头显上的 localhost" :
            "此浏览器未提供沉浸式 WebXR 与 WebGL 2";
        }
        return;
      }
      navigator.xr.isSessionSupported("immersive-vr").then(supported => {
        button.hidden = !supported;
        button.onclick = enter;
      }).catch(report);
    },
    schedule(callback) {
      const session = this.session;
      if (!session) return window.requestAnimationFrame(callback);
      return session.requestAnimationFrame((time,frame) => {
        if (this.session !== session) return;
        try {
          this.pose = capture(frame);
          callback(time);
          if (this.pose && sourceFb[0] && sourceFb[1]) present();
        } catch (e) {
          report(e);
          session.end().catch(report);
        }
      });
    },
    setViews(left, right, w, h) {
      width = w;
      height = h;
      clearViews();
      if (!w || !h || !this.session) return;
      const old = gl.getParameter(gl.READ_FRAMEBUFFER_BINDING);
      try {
        for (let i=0; i<2; ++i) {
          const texture = findTexture(i === 0 ? left : right);
          if (!texture) throw Error("未能取得 Unity 双眼纹理");
          sourceFb[i] = gl.createFramebuffer();
          gl.bindFramebuffer(gl.READ_FRAMEBUFFER, sourceFb[i]);
          gl.framebufferTexture2D(gl.READ_FRAMEBUFFER, gl.COLOR_ATTACHMENT0, gl.TEXTURE_2D, texture, 0);
          if (gl.checkFramebufferStatus(gl.READ_FRAMEBUFFER) !== gl.FRAMEBUFFER_COMPLETE)
            throw Error("WebGL 眼部画面缓冲未就绪");
        }
      } catch(e) {
        report(e);
        this.session.end().catch(report);
      } finally {
        gl.bindFramebuffer(gl.READ_FRAMEBUFFER, old);
      }
    }
  };

  function clearViews() {
    for (let i=0;i<2;++i) {
      if (sourceFb[i]) gl.deleteFramebuffer(sourceFb[i]);
      sourceFb[i] = null;
    }
  }

  function report(error) {
    console.error("[SunshineXR]", error);
    notice.hidden = false;
    notice.textContent = "VR 启动或渲染遇到问题 · " + (error.message || error);
  }
  async function enter() {
    if (button.disabled || api.session) return;
    notice.hidden = true;
    button.disabled = true;
    let session;
    try {
      // This call must occur directly in a user gesture, before any await.
      session = await navigator.xr.requestSession("immersive-vr", {requiredFeatures:["local"]});
      session.addEventListener("end", () => {
        if (api.session === session) {
          api.session = null;
          api.pose = false;
          data.fill(0);
          clearViews();
          if (switched) switchClock(false);
          switched = false;
          layer = space = null;
        }
        button.disabled = false;
        button.hidden = false;
      }, {once:true});
      if (gl.makeXRCompatible) await gl.makeXRCompatible();
      space = await session.requestReferenceSpace("local");
      layer = new XRWebGLLayer(session, gl, {
        alpha:false, antialias:false, depth:false, stencil:false,
        ignoreDepthValues:true, framebufferScaleFactor:scale
      });
      session.updateRenderState({baseLayer:layer, depthNear:.045, depthFar:240});
      api.session = session;
      button.hidden = true;
      document.exitPointerLock?.();
      switchClock(true);
      switched = true;
    } catch(e) {
      report(e);
      if (session) await session.end().catch(report);
      button.disabled = false;
      button.hidden = false;
    }
  }

  function writePose(i, transform) {
    const p = transform.position, q = transform.orientation;
    data[i] = p.x; data[i+1] = p.y; data[i+2] = p.z;
    data[i+3] = q.x; data[i+4] = q.y; data[i+5] = q.z; data[i+6] = q.w;
  }
  function axis(x) {
    const v = Math.abs(x);
    return v > .18 ? Math.sign(x) * Math.min(1,(v-.18)/.82) : 0;
  }
  function capture(frame) {
    const pose = frame.getViewerPose(space);
    if (!pose || !layer || pose.views.length !== 2) return false;
    data.fill(0, 53);
    writePose(0,pose.transform);
    for (const view of pose.views) {
      const side = view.eye === "right" ? 1 : 0;
      const offset = 7 + 23 * side;
      writePose(offset,view.transform);
      data.set(view.projectionMatrix, offset+7);
      const vp = viewports[side] = layer.getViewport(view);
      data[80] = Math.max(data[80], vp.width);
      data[81] = Math.max(data[81], vp.height);
    }
    if (frame.session.visibilityState !== "visible") return true;
    for (const input of frame.session.inputSources) {
      if (input.handedness !== "left" && input.handedness !== "right") continue;
      const hand = input.handedness === "left" ? 0 : 1;
      const ray = frame.getPose(input.targetRaySpace, space);
      if (!ray) continue;
      writePose(53 + 7*hand, ray.transform);
      data[67+hand] = 1;
      const pad = input.gamepad;
      if (!pad) continue;
      const button = k => pad.buttons[k] && (pad.buttons[k].pressed || pad.buttons[k].value > .55) ? 1 : 0;
      const b = 72+4*hand;
      data[b] = button(0);
      data[b+1] = button(1);
      data[b+2] = button(4);
      data[b+3] = button(5);
      const i = pad.axes.length >= 4 ? 2 : 0;
      if (hand === 0) {
        data[69] = axis(pad.axes[i]);
        data[70] = -axis(pad.axes[i+1]);
      } else data[71] = axis(pad.axes[i]);
    }
    return true;
  }

  // RenderTextures and XRWebGLLayer use bottom-left WebGL coordinates.
  // Only the read and draw FBOs and the scissor enable change. Restore them for Unity.
  function present() {
    const previousRead = gl.getParameter(gl.READ_FRAMEBUFFER_BINDING);
    const previousDraw = gl.getParameter(gl.DRAW_FRAMEBUFFER_BINDING);
    const scissor = gl.isEnabled(gl.SCISSOR_TEST);
    try {
      if (scissor) gl.disable(gl.SCISSOR_TEST);
      gl.bindFramebuffer(gl.DRAW_FRAMEBUFFER,layer.framebuffer);
      for (let i=0;i<2;++i) {
        const vp = viewports[i];
        gl.bindFramebuffer(gl.READ_FRAMEBUFFER,sourceFb[i]);
        gl.blitFramebuffer(0,0,width,height, vp.x,vp.y,vp.x+vp.width,vp.y+vp.height,
          gl.COLOR_BUFFER_BIT, gl.LINEAR);
      }
    } finally {
      gl.bindFramebuffer(gl.READ_FRAMEBUFFER,previousRead);
      gl.bindFramebuffer(gl.DRAW_FRAMEBUFFER,previousDraw);
      if (scissor) gl.enable(gl.SCISSOR_TEST);
    }
  }
})();
