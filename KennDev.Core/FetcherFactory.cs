using KennDev.Core.Fetcher;

namespace KennDev.Core;

public static class FetcherFactory
{
    /// <summary>
    /// L?y b? phân tích Info theo các tình hu?ng khác nhau
    /// </summary>
    /// <param name="aidOri"></param>
    /// <returns>IFetcher</returns>
    public static IFetcher CreateFetcher(string aidOri, bool useIntlApi)
    {
        IFetcher fetcher = new NormalInfoFetcher();
        if (aidOri.StartsWith("cheese"))
        {
            fetcher = new CheeseInfoFetcher();
        }
        else if (aidOri.StartsWith("ep"))
        {
            fetcher = useIntlApi ? new IntlBangumiInfoFetcher() : new BangumiInfoFetcher();
        }
        else if (aidOri.StartsWith("mid"))
        {
            fetcher = new SpaceVideoFetcher();
        }
        else if (aidOri.StartsWith("listBizId"))
        {
            fetcher = new MediaListFetcher();
        }
        else if (aidOri.StartsWith("seriesBizId"))
        {
            fetcher = new SeriesListFetcher();
        }
        else if (aidOri.StartsWith("favId"))
        {
            fetcher = new FavListFetcher();
        }
        return fetcher;
    }
}