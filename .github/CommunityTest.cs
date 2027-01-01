using System;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.IO;
using System.Linq;
using System.Reflection;

class CommunityTest : HttpMessageHandler {
    int step;
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage req,CancellationToken ct){
        var url=req.RequestUri.AbsolutePath;
        var body=req.Content==null?"":await req.Content.ReadAsStringAsync();
        string response="{}";
        if(req.RequestUri.Host!="api.github.com")throw new Exception(url);
        switch(++step){
        case 1: response="{\"login\":\"tester\"}";break;
        case 2: response="{\"sha\":\"commit\"}";break;
        case 3: response="{\"tree\":[]}";break;
        case 4: return new HttpResponseMessage(HttpStatusCode.NotFound);
        case 5: if(!url.EndsWith("/forks"))throw new Exception(url);break;
        case 6: response="{\"source\":{\"full_name\":\"ChristmasFox/FluentIcons\"}}";break;
        case 7: if(!url.EndsWith("/git/refs")||!body.Contains("commit"))throw new Exception(url);break;
        case 8: if(!url.EndsWith("/contents/Icons/Example.ico")||!body.Contains("content"))throw new Exception(url);break;
        case 9: if(!url.EndsWith("/pulls")||!body.Contains("tester:icon/"))throw new Exception(url);
            response="{\"html_url\":\"https://github.com/ChristmasFox/FluentIcons/pull/123\"}";break;
        default:throw new Exception(url);
        }
        return new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent(response)};
    }
    static void Main(){
        var t=Assembly.LoadFrom("FluentIcons.exe").GetType("Studio");
        var flags=BindingFlags.Static|BindingFlags.NonPublic;
        var method=t.GetMethod("SubmitIcon",flags);
        using(var http=new HttpClient(new CommunityTest())){
            var job=(Task<string>)method.Invoke(null,new object[]{http,"Example",File.ReadAllBytes("Icons/微信.ico")});
            if(!job.GetAwaiter().GetResult().EndsWith("/123"))throw new Exception();
        }
        Console.WriteLine("Mock fork, branch, upload and PR passed");
    }
}
