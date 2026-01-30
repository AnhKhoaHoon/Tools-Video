using KennDev.Core.Entity;
using System.Text.Json;
using static KennDev.Core.Entity.Entity;
using static KennDev.Core.Util.HTTPUtil;

namespace KennDev.Core.Fetcher;

/// <summary>
/// Phân tích danh sách (Series)
/// https://space.bilibili.com/23630128/channel/seriesdetail?sid=340933
/// </summary>
public class SeriesListFetcher : IFetcher
{
    public async Task<VInfo> FetchAsync(string id)
    {
        //S? d?ng code t? KennDevMediaListFetcher.cs
        //Ch? thay d?i id = id.Substring(12); và type=5 trong d?a ch? API
        id = id[12..];
        var api = $"https://api.bilibili.com/x/v1/medialist/info?type=5&biz_id={id}&tid=0";
        var json = await GetWebSourceAsync(api);
        using var infoJson = JsonDocument.Parse(json);
        var data = infoJson.RootElement.GetProperty("data");
        var listTitle = data.GetProperty("title").GetString()!;
        var intro = data.GetProperty("intro").GetString()!;
        long pubTime = data.GetProperty("ctime").GetInt64();

        List<Page> pagesInfo = new();
        bool hasMore = true;
        var oid = "";
        int index = 1;
        while (hasMore)
        {
            var listApi = $"https://api.bilibili.com/x/v2/medialist/resource/list?type=5&oid={oid}&otype=2&biz_id={id}&bvid=&with_current=true&mobi_app=web&ps=20&direction=false&sort_field=1&tid=0&desc=true";
            json = await GetWebSourceAsync(listApi);
            using var listJson = JsonDocument.Parse(json);
            data = listJson.RootElement.GetProperty("data");
            hasMore = data.GetProperty("has_more").GetBoolean();
            foreach (var m in data.GetProperty("media_list").EnumerateArray())
            {
                // Ch? x? lý các video chua h?t h?n (gi? logic gi?ng v?i phân tích danh sách yêu thích)
                if (m.TryGetProperty("attr", out var attrElem) && attrElem.GetInt32() != 0)
                    continue;

                var pageCount = m.GetProperty("page").GetInt32();
                var desc = m.GetProperty("intro").GetString()!;
                var ownerName = m.GetProperty("upper").GetProperty("name").ToString();
                var ownerMid = m.GetProperty("upper").GetProperty("mid").ToString();
                foreach (var page in m.GetProperty("pages").EnumerateArray())
                {
                    Page p = new(index++,
                        m.GetProperty("id").ToString(),
                        page.GetProperty("id").ToString(),
                        "", //epid
                        pageCount == 1 ? m.GetProperty("title").ToString() : $"{m.GetProperty("title")}_P{page.GetProperty("page")}_{page.GetProperty("title")}", //1 ph?n dùng tiêu d? ngoài, nhi?u ph?n ghép tiêu d? con bên trong
                        page.GetProperty("duration").GetInt32(),
                        page.GetProperty("dimension").GetProperty("width").ToString() + "x" + page.GetProperty("dimension").GetProperty("height").ToString(),
                        m.GetProperty("pubtime").GetInt64(),
                        m.GetProperty("cover").ToString(),
                        desc,
                        ownerName,
                        ownerMid);
                    if (!pagesInfo.Contains(p)) pagesInfo.Add(p);
                    else index--;
                }
                oid = m.GetProperty("id").ToString();
            }
        }

        var info = new VInfo
        {
            Title = listTitle.Trim(),
            Desc = intro.Trim(),
            Pic = "",
            PubTime = pubTime,
            PagesInfo = pagesInfo,
            IsBangumi = false
        };

        return info;
    }
}