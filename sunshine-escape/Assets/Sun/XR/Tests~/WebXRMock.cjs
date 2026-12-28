// Node-only protocol regression. This doesn't validate a physical headset, GPU or Unity WebGL runtime.
const assert = require("node:assert/strict");
const vm = require("node:vm");
const fs = require("node:fs");
const path = require("node:path");

(async () => {
  const heap = new Float32Array(100);
  const lib = {}, button={}, warning={}, calls=[];
  let xrFrame, onEnd;
  const gl = {
    READ_FRAMEBUFFER_BINDING:100, DRAW_FRAMEBUFFER_BINDING:101,
    READ_FRAMEBUFFER:1, DRAW_FRAMEBUFFER:2, FRAMEBUFFER_COMPLETE:10,
    COLOR_BUFFER_BIT:4, LINEAR:6,
    makeXRCompatible:async()=>{},
    createFramebuffer:()=>({}), deleteFramebuffer:()=>{},
    getParameter:k=>k===100?"oldR":"oldD", isEnabled:()=>true,
    bindFramebuffer:(type,id)=>calls.push(["bind",type,id]),
    framebufferTexture2D:()=>{}, checkFramebufferStatus:()=>10,
    enable:()=>calls.push(["on"]),disable:()=>calls.push(["off"]),
    blitFramebuffer:(...args)=>calls.push(["blit",...args])
  };
  const session = {
    addEventListener:(_,fn)=>onEnd=fn, end:async()=>onEnd(),
    updateRenderState:()=>{}, requestAnimationFrame:fn=>xrFrame=fn,
    requestReferenceSpace:async()=>({}),visibilityState:"visible",
    inputSources:[
      {handedness:"left",targetRaySpace:-1,gamepad:{axes:[0,0,.59,-1],buttons:[]}},
      {handedness:"right",targetRaySpace:1,gamepad:{axes:[0,0,-1,0],buttons:[{pressed:true},{value:.1},0,0,{value:1},{value:0}]}}
    ]
  };
  const transform=x=>({position:{x,y:.02,z:-.7},orientation:{x:0,y:0,z:0,w:1}});
  const frame={
    session,
    getViewerPose:()=>({transform:transform(0),views:["left","right"].map((eye,n)=>({
      eye,transform:transform(n*.064-.032),projectionMatrix:Float32Array.from({length:16},(_,i)=>n*100+i)}))}),
    getPose:x=>({transform:transform(x)})
  };
  const Browser = {requestAnimationFrame:()=>123,mainLoop:{timingMode:0,timingValue:33,pause:()=>{},resume:()=>{}}};
  const context = vm.createContext({
    window:{isSecureContext:true},document:{querySelector:s=>s==="#xr-button"?button:warning},
    navigator:{xr:{requestSession:async()=>session,isSessionSupported:async()=>true}},
    location:{search:""},URLSearchParams,console,
    XRWebGLLayer:class {
      constructor(){this.framebuffer="XR";}
      getViewport(view){return{x:view.eye==="left"?0:1024,y:0,width:1024,height:950};}
    },
    HEAPF32:heap,GLctx:gl,GL:{textures:[null,"left","right"]},Browser,mergeInto:Object.assign,LibraryManager:{library:lib}
  });
  for(const f of ["../../../WebGLTemplates/SunshineXR/sunxr.js","../Plugins/WebGL/SunshineXR.jslib"]){
    vm.runInContext(fs.readFileSync(path.join(__dirname,f),"utf8"),context,{filename:f});
  }
  lib.SunnyXRSetup();
  await new Promise(resolve=>setImmediate(resolve));
  assert.equal(button.hidden,false);
  const addr=12,data=heap.subarray(3);
  assert.equal(lib.SunnyXRRead(addr),0);
  await button.onclick();
  assert.equal(lib.SunnyXRRead(addr),1);
  assert.equal(Browser.mainLoop.timingMode,1);
  let frames=0;
  Browser.requestAnimationFrame(()=>{
    frames++;
    assert.equal(lib.SunnyXRRead(addr),2);
    lib.SunnyXRViews(1,2,900,900);
  });
  xrFrame(20,frame);
  assert.equal(frames,1);
  assert(Math.abs(data[7]+.032)<.001 && Math.abs(data[30]-.032)<.001);
  assert.equal(data[14+15],15);
  assert.equal(data[37+15],115);
  assert.equal(data[53],-1);
  assert.equal(data[60],1);
  assert.equal(data[69],.5); assert.equal(data[70],1); assert.equal(data[71],-1);
  assert.deepEqual([...data.slice(76,82)],[1,0,1,0,1024,950]);
  assert.deepEqual(calls.filter(a=>a[0]==="blit"),[
    ["blit",0,0,900,900,0,0,1024,950,4,6],["blit",0,0,900,900,1024,0,2048,950,4,6]
  ]);
  assert.deepEqual(calls.slice(-3),[["bind",1,"oldR"],["bind",2,"oldD"],["on"]]);
  session.visibilityState="visible-blurred";
  Browser.requestAnimationFrame(()=>lib.SunnyXRRead(addr));
  xrFrame(32,frame);
  assert(data.slice(67,80).every(x=>x===0));
  await session.end();
  assert.equal(lib.SunnyXRRead(addr),0);
  assert.equal(Browser.mainLoop.timingValue,33);
  assert.equal(Browser.requestAnimationFrame(),123);
  console.log("WebXR mock OK: stereo pose, input, render submission, GL state, focus loss, session end");
})().catch(e=>{console.error(e);process.exitCode=1;});
