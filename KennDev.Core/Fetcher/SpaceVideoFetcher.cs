using KennDev.Core.Entity;
using System.Text.Json;
using static KennDev.Core.Util.HTTPUtil;
using static KennDev.Core.Logger;

namespace KennDev.Core.Fetcher;

public class SpaceVideoFetcher : IFetcher
{
    public async Task<VInfo> FetchAsync(string id)
    {
        id = id[4..];
        // using the live API can bypass w_rid
        string userInfoApi = $"https://api.live.bilibili.com/live_user/v1/Master/info?uid={id}";
        string userName = GetValidFileName(JsonDocument.Parse(await GetWebSourceAsync(userInfoApi)).RootElement.GetProperty("data").GetProperty("info").GetProperty("uname").ToString(), ".", true);
        List<string> urls = new();
        int pageSize = 50;
        int pageNumber = 1;
        var api = Parser.WbiSign($"mid={id}&order=pubdate&pn={pageNumber}&ps={pageSize}&tid=0&wts={DateTimeOffset.Now.ToUnixTimeSeconds().ToString()}");
        api = $"https://api.bilibili.com/x/space/wbi/arc/search?{api}";
        string json = await GetWebSourceAsync(api);
        var infoJson = JsonDocument.Parse(json);
        var pages = infoJson.RootElement.GetProperty("data").GetProperty("list").GetProperty("vlist").EnumerateArray();
        foreach (var page in pages)
        {
            urls.Add($"https://www.bilibili.com/video/av{page.GetProperty("aid")}");
        }
        int totalCount = infoJson.RootElement.GetProperty("data").GetProperty("page").GetProperty("count").GetInt32();
        int totalPage = (int)Math.Ceiling((double)totalCount / pageSize);
        while (pageNumber < totalPage)
        {
            pageNumber++;
            urls.AddRange(await GetVideosByPageAsync(pageNumber, pageSize, id));
        }
        await File.WriteAllTextAsync($"Video_dang_cua_{userName}.txt", string.Join(Environment.NewLine, urls));
        Log("Hi?n t?i trình t?i không h? tr? t?i t?t c? video c?a ngu?i dùng, tuy nhiên chuong trình dã l?y du?c t?t c? d?a ch? video c?a ngu?i dùng này, b?n có th? s? d?ng batch script ho?c các phuong ti?n khác d? g?i chuong trình này và t?i hàng lo?t. Trên Windows b?n có th? dùng code sau:");
        Console.WriteLine();
        Console.WriteLine(@"@echo Off
For /F %%a in (urls.txt) Do (KennDev.exe ""%%a"")
pause");
        Console.WriteLine();
        throw new Exception("T?m th?i chua h? tr? tính nang này");
    }

    static async Task<List<string>> GetVideosByPageAsync(int pageNumber, int pageSize, string mid)
    {
        List<string> urls = new();
        var api = Parser.WbiSign($"mid={mid}&order=pubdate&pn={pageNumber}&ps={pageSize}&tid=0&wts={DateTimeOffset.Now.ToUnixTimeSeconds().ToString()}");
        api = $"https://api.bilibili.com/x/space/wbi/arc/search?{api}";
        string json = await GetWebSourceAsync(api);
        var infoJson = JsonDocument.Parse(json);
        var pages = infoJson.RootElement.GetProperty("data").GetProperty("list").GetProperty("vlist").EnumerateArray();
        foreach (var page in pages)
        {
            urls.Add($"https://www.bilibili.com/video/av{page.GetProperty("aid")}");
        }
        return urls;
    }

    private static string GetValidFileName(string input, string re = ".", bool filterSlash = false)
    {
        string title = input;
        foreach (char invalidChar in Path.GetInvalidFileNameChars())
        {
            title = title.Replace(invalidChar.ToString(), re);
        }
        if (filterSlash)
        {
            title = title.Replace("/", re);
            title = title.Replace("\\", re);
        }
        return title;
    }
}