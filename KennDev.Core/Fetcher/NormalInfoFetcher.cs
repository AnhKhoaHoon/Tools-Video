using KennDev.Core.Entity;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml;
using static KennDev.Core.Entity.Entity;
using static KennDev.Core.Util.HTTPUtil;

namespace KennDev.Core.Fetcher;

public partial class NormalInfoFetcher : IFetcher
{
    public async Task<VInfo> FetchAsync(string id)
    {
        string api = $"https://api.bilibili.com/x/web-interface/view?aid={id}";
        string json = await GetWebSourceAsync(api);
        using var infoJson = JsonDocument.Parse(json);
        var data = infoJson.RootElement.GetProperty("data");
        string title = data.GetProperty("title").ToString();
        string desc = data.GetProperty("desc").ToString();
        string pic = data.GetProperty("pic").ToString();
        var owner = data.GetProperty("owner");
        string ownerMid = owner.GetProperty("mid").ToString();
        string ownerName = owner.GetProperty("name").ToString();
        long pubTime = data.GetProperty("pubdate").GetInt64();
        bool bangumi = false;
        var bvid = data.GetProperty("bvid").ToString();
        var cid = data.GetProperty("cid").GetInt64();

        // Video tuong tác 1:Có 0:Không
        var isSteinGate = data.GetProperty("rights").GetProperty("is_stein_gate").GetInt16();

        // Thông tin ph?n
        List<Page> pagesInfo = new();
        var pages = data.GetProperty("pages").EnumerateArray().ToList();
        foreach (var page in pages)
        {
            Page p = new(page.GetProperty("page").GetInt32(),
                id,
                page.GetProperty("cid").ToString(),
                "", //epid
                page.GetProperty("part").ToString().Trim(),
                page.GetProperty("duration").GetInt32(),
                page.GetProperty("dimension").GetProperty("width").ToString() + "x" + page.GetProperty("dimension").GetProperty("height").ToString(),
                pubTime, //Video ph?n không có th?i gian dang
                "",
                "",
                ownerName,
                ownerMid
            );
            pagesInfo.Add(p);
        }

        if (isSteinGate == 1) // L?y thông tin ph?n video tuong tác
        {
            var playerSoApi = $"https://api.bilibili.com/x/player.so?bvid={bvid}&id=cid:{cid}";
            var playerSoText = await GetWebSourceAsync(playerSoApi);
            var playerSoXml = new XmlDocument();
            playerSoXml.LoadXml($"<root>{playerSoText}</root>");
                
            var interactionNode = playerSoXml.SelectSingleNode("//interaction");

            if (interactionNode is { InnerText.Length: > 0 })
            {
                var graphVersion = JsonDocument.Parse(interactionNode.InnerText).RootElement
                    .GetProperty("graph_version").GetInt64();
                var edgeInfoApi = $"https://api.bilibili.com/x/stein/edgeinfo_v2?graph_version={graphVersion}&bvid={bvid}";
                var edgeInfoJson = await GetWebSourceAsync(edgeInfoApi);
                var edgeInfoData = JsonDocument.Parse(edgeInfoJson).RootElement.GetProperty("data");
                var questions = edgeInfoData.GetProperty("edges").GetProperty("questions").EnumerateArray()
                    .ToList();
                var index = 2; // Index ph?n video tuong tác b?t d?u t? 2
                foreach (var question in questions)
                {
                    var choices = question.GetProperty("choices").EnumerateArray().ToList();
                    foreach (var page in choices)
                    {
                        Page p = new(index++,
                            id,
                            page.GetProperty("cid").ToString(),
                            "", //epid
                            page.GetProperty("option").ToString().Trim(),
                            0,
                            "",
                            pubTime, //Video ph?n không có th?i gian dang
                            "",
                            "",
                            ownerName,
                            ownerMid
                        );
                        pagesInfo.Add(p);
                    }
                }
            }
            else
            {
                throw new Exception("L?y thông tin ph?n video tuong tác th?t b?i");
            }
        }

        try
        {
            if (data.GetProperty("redirect_url").ToString().Contains("bangumi"))
            {
                bangumi = true;
                string epId = EpIdRegex().Match(data.GetProperty("redirect_url").ToString()).Groups[1].Value;
                //N?i dung bangumi thu?ng không có ph?n, n?u có ph?n thì không c?n tham s? epId
                if (pages.Count == 1)
                {
                    pagesInfo.ForEach(p => p.epid = epId);
                }
            }
        }
        catch { }

        var info = new VInfo
        {
            Title = title.Trim(),
            Desc = desc.Trim(),
            Pic = pic,
            PubTime = pubTime,
            PagesInfo = pagesInfo,
            IsBangumi = bangumi,
            IsSteinGate = isSteinGate == 1
        };

        return info;
    }

    [GeneratedRegex("ep(\\d+)")]
    private static partial Regex EpIdRegex();
}