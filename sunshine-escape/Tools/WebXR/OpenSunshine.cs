// Windows .NET Framework 4 console launcher. No web server installation or URL ACL required.
using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Collections.Generic;
using System.Globalization;

internal static class OpenSunshine
{
    private const int Port = 8096;
    private const string Url = "http://localhost:8096/";
    private static readonly string Root = AppDomain.CurrentDomain.BaseDirectory;
    private static readonly string Build = Path.Combine(Root, "Build");
    // Keys are exact decoded URLs; file names come exclusively from this local catalog.
    private static readonly Dictionary<string, string> Files = new Dictionary<string,string>(StringComparer.Ordinal);
    private static readonly Semaphore Slots = new Semaphore(12,12);
    private static volatile bool Stopping;

    private static bool Plain(string path)
    {
        return (File.GetAttributes(path) & FileAttributes.ReparsePoint) == 0;
    }

    private static string Mime(string file)
    {
        switch(Path.GetExtension(file).ToLowerInvariant())
        {
            case ".js":   return "text/javascript; charset=utf-8";
            case ".wasm": return "application/wasm";
            case ".data": return "application/octet-stream";
            case ".html": return "text/html; charset=utf-8";
            default: return null;
        }
    }

    private static bool Catalog()
    {
        var html = Path.Combine(Root, "index.html");
        var script = Path.Combine(Root, "sunxr.js");
        if(!File.Exists(html) || !File.Exists(script) || !Directory.Exists(Build) ||
            !Plain(html) || !Plain(script) || !Plain(Build)) return false;
        Files.Add("/", html);
        Files.Add("/index.html", html);
        Files.Add("/sunxr.js", script);
        bool loader=false, wasm=false, data=false, framework=false;
        foreach(string file in Directory.GetFiles(Build))
        {
            string key = Path.GetFileName(file);
            string extension = Path.GetExtension(key).ToLowerInvariant();
            if ((extension!=".js" && extension!=".wasm" && extension!=".data") || !Plain(file)) continue;
            Files.Add("/Build/" + key, file);
            loader |= key.EndsWith(".loader.js", StringComparison.OrdinalIgnoreCase);
            framework |= key.EndsWith(".framework.js", StringComparison.OrdinalIgnoreCase);
            wasm |= extension==".wasm";
            data |= extension==".data";
        }
        return loader && framework && data && wasm;
    }

    private static void Headers(Stream output, string status, long size, string mime)
    {
        var headers = "HTTP/1.1 " + status + "\r\n" +
            "Content-Length: " + size.ToString(CultureInfo.InvariantCulture) + "\r\n" +
            "Content-Type: " + mime + "\r\n" +
            "Cache-Control: no-store\r\n" +
            "X-Content-Type-Options: nosniff\r\n" +
            "X-Frame-Options: DENY\r\n" +
            "Cross-Origin-Resource-Policy: same-origin\r\n" +
            "Referrer-Policy: no-referrer\r\n" +
            (status.StartsWith("405") ? "Allow: GET, HEAD\r\n" : "") +
            "Connection: close\r\n\r\n";
        byte[] bytes = Encoding.ASCII.GetBytes(headers);
        output.Write(bytes,0,bytes.Length);
    }

    private static void Reject(Stream stream, string status)
    {
        Headers(stream, status, 0, "text/plain; charset=utf-8");
    }

    private static void Respond(NetworkStream stream)
    {
        var buf = new byte[16384];
        int used=0;
        string request=null;
        while(used < buf.Length)
        {
            int n = stream.Read(buf,used,buf.Length-used);
            if(n==0) return;
            int begin = Math.Max(3,used);
            used+=n;
            for(int k=begin;k<used;k++)
            {
                if(buf[k-3]==13 && buf[k-2]==10 && buf[k-1]==13 && buf[k]==10)
                {
                    request=Encoding.ASCII.GetString(buf,0,k-3);
                    break;
                }
            }
            if(request!=null) break;
        }
        if(request==null){ Reject(stream,"431 Request Header Fields Too Large"); return; }
        string[] lines=request.Split(new[]{"\r\n"},StringSplitOptions.None);
        string[] start=lines[0].Split(' ');
        if(start.Length!=3 || !start[1].StartsWith("/") || (start[2]!="HTTP/1.1" && start[2]!="HTTP/1.0"))
        { Reject(stream,"400 Bad Request"); return; }
        if(start[0]!="GET" && start[0]!="HEAD") { Reject(stream,"405 Method Not Allowed"); return; }

        string host=null, origin=null;
        for(int i=1;i<lines.Length;i++)
        {
            int j=lines[i].IndexOf(':');
            if(j<1){ Reject(stream,"400 Bad Request"); return; }
            string name=lines[i].Substring(0,j).Trim().ToLowerInvariant();
            string value=lines[i].Substring(j+1).Trim().ToLowerInvariant();
            if(name=="host")
            {
                if(host!=null){ Reject(stream,"400 Bad Request"); return; }
                host=value;
            }
            if(name=="origin") origin=value;
        }
        if((host!="127.0.0.1:8096" && host!="localhost:8096") || (origin!=null && origin!="http://"+host))
        { Reject(stream,"403 Forbidden"); return; }

        string key;
        try { key=Uri.UnescapeDataString(start[1].Split('?')[0]); }
        catch(UriFormatException){ Reject(stream,"400 Bad Request"); return; }
        string file;
        if(!Files.TryGetValue(key,out file) || !File.Exists(file) || !Plain(Build) || !Plain(file))
        { Reject(stream,"404 Not Found"); return; }
        using(FileStream source=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.Read,65536,FileOptions.SequentialScan))
        {
            Headers(stream,"200 OK",source.Length,Mime(file));
            if(start[0]=="GET") source.CopyTo(stream,65536);
        }
    }

    private static void Client(object accepted)
    {
        try
        {
            using(TcpClient client=(TcpClient)accepted)
            {
                client.ReceiveTimeout=6000;
                client.SendTimeout=30000;
                using(NetworkStream stream=client.GetStream()) Respond(stream);
            }
        }
        catch(IOException) {}
        catch(UnauthorizedAccessException) {}
        catch(SocketException) {}
        finally { Slots.Release(); }
    }

    private static int Fail(string detail)
    {
        Console.Error.WriteLine(detail);
        if(!Console.IsInputRedirected)
        {
            Console.Error.WriteLine("按回车键退出。");
            Console.ReadLine();
        }
        return 1;
    }

    private static int Main(string[] args)
    {
        if(args.Length!=0)
        {
            Console.WriteLine("OpenSunshine.exe 无需命令行参数。");
            return 2;
        }
        var server=new TcpListener(IPAddress.Loopback,Port);
        try
        {
            if(!Catalog()) return Fail("找不到完整的游戏。请先解压全部文件，再从 index.html 所在文件夹启动。");
            server.ExclusiveAddressUse=true;
            server.Start(12);
            Console.CancelKeyPress += delegate(object sender, ConsoleCancelEventArgs e)
            {
                e.Cancel=true;
                Stopping=true;
                server.Stop();
            };
            Console.WriteLine("向着阳光的盛大逃亡   /   向阳大学");
            Console.WriteLine("本地服务已启动，仅监听本机 127.0.0.1:8096。");
            Console.WriteLine();
            Console.WriteLine("电脑试玩       在浏览器打开 " + Url);
            Console.WriteLine("PICO 头显      已授权 USB 调试时，请在另一终端手动执行");
            Console.WriteLine("               adb reverse tcp:8096 tcp:8096");
            Console.WriteLine("               在头显浏览器中打开 " + Url + " 并选择「进入 VR」。");
            Console.WriteLine();
            Console.WriteLine("保持窗口开启。按 Ctrl+C 停止，或关闭窗口。");
            while(!Stopping)
            {
                TcpClient client=server.AcceptTcpClient();
                if(Slots.WaitOne(0)) ThreadPool.QueueUserWorkItem(Client,client);
                else client.Close();
            }
            return 0;
        }
        catch(SocketException e)
        {
            if(Stopping) return 0;
            return Fail("无法在本机启动服务。请确认端口 8096 没有被占用。\n" + e.Message);
        }
        catch(ObjectDisposedException){return Stopping?0:1;}
        catch(IOException e){return Fail("读取构建文件时出错。\n"+e.Message);}
        catch(UnauthorizedAccessException e){return Fail("无法读取游戏目录。\n"+e.Message);}
        finally { server.Stop(); }
    }
}
