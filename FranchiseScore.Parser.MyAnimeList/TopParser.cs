using FranchiseScore.Core.Dtos;
using FranchiseScore.Core.Enums;
using FranchiseScore.Data.Interfaces.Repositories;
using HtmlAgilityPack;
using Microsoft.Extensions.DependencyInjection;
using System.Diagnostics;
using System.Globalization;
using System.Net;

namespace FranchiseScore.Parser.MyAnimeList
{
    public class AnimeScoreNotFoundException : Exception
    {
        public AnimeScoreNotFoundException() : base() { }

        public AnimeScoreNotFoundException(string message) : base(message) { }

        public AnimeScoreNotFoundException(string? message, Exception? innerException) : base(message, innerException) { }
    }

    public class TopParser(
        [FromKeyedServices("demographic")] IBaseRepository<IdNameDto> demographicRepository,
        [FromKeyedServices("genre")] IBaseRepository<IdNameDto> genreRepository,
        [FromKeyedServices("source")] IBaseRepository<IdNameDto> sourceRepository,
        [FromKeyedServices("studio")] IBaseRepository<IdNameDto> studioRepository,
        [FromKeyedServices("theme")] IBaseRepository<IdNameDto> themeRepository,
        IFranchiseRepository franchiseRepository,
        ITitleRepository titleRepository)
    {
        private int _limit = 0;
        private readonly string _url = "https://myanimelist.net/topanime.php?limit=";
        private readonly IBaseRepository<IdNameDto> _demographicRepository = demographicRepository ?? throw new ArgumentNullException(nameof(demographicRepository));
        private readonly IBaseRepository<IdNameDto> _genreRepository = genreRepository ?? throw new ArgumentNullException(nameof(genreRepository));
        private readonly IBaseRepository<IdNameDto> _sourceRepository = sourceRepository ?? throw new ArgumentNullException(nameof(sourceRepository));
        private readonly IBaseRepository<IdNameDto> _studioRepository = studioRepository ?? throw new ArgumentNullException(nameof(studioRepository));
        private readonly IBaseRepository<IdNameDto> _themeRepository = themeRepository ?? throw new ArgumentNullException(nameof(themeRepository));
        private readonly IFranchiseRepository _franchiseRepository = franchiseRepository ?? throw new ArgumentNullException(nameof(franchiseRepository));
        private readonly ITitleRepository _titleRepository = titleRepository ?? throw new ArgumentNullException(nameof(titleRepository));

        public async Task StartAsync(CancellationToken cancellationToken = default)
        {
            using var httpClient = new HttpClient();
            httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (compatible; Bot/1.0)");
            var xpath = ".//table[@class='top-ranking-table']/tr/td/div/div/h3/a";

            var lastFranchiseId = await _franchiseRepository.GetLastAsync(cancellationToken);
            if (lastFranchiseId is not null)
            {
                await _titleRepository.DeleteByFranchiseIdAsync((int)lastFranchiseId, cancellationToken);
                await _franchiseRepository.DeleteAsync((int)lastFranchiseId, cancellationToken);
            }

            for (_limit = 0; ; _limit += 50)
            {
                using var doc = await httpClient.GetAsync(_url + _limit.ToString(), cancellationToken);

                if (!doc.IsSuccessStatusCode)
                {
                    Debug.WriteLine($"Request failed: {(int)doc.StatusCode} {doc.ReasonPhrase}");
                    await Task.Delay(TimeSpan.FromSeconds(5), cancellationToken);
                    continue;
                }

                var html = await doc.Content.ReadAsStringAsync(cancellationToken);
                var docHtml = new HtmlDocument();
                docHtml.LoadHtml(html);

                var nodes = docHtml.DocumentNode.SelectNodes(xpath);

                if (nodes == null || nodes.Count == 0)
                {
                    Debug.WriteLine("No matching nodes found");
                    await Task.Delay(TimeSpan.FromSeconds(5), cancellationToken);
                    continue;
                }

                var urls = nodes.Select(x => x.GetAttributeValue("href", string.Empty));

                foreach (var url in urls)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    if (await _titleRepository.IsUrlExistsAsync(url, cancellationToken))
                    {
                        continue;
                    }

                    List<TitleDto> titles = [];
                    try
                    {
                        await ParsingTitleAsync(url, titles, httpClient, cancellationToken);
                    }
                    catch (AnimeScoreNotFoundException ex)
                    {
                        Debug.WriteLine($"Anime score not found for {url}: {ex.Message}");
                        return;
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine($"{ex.Message}");
                        throw;
                    }
                    await Task.Delay(TimeSpan.FromSeconds(5), cancellationToken);

                    if (titles.Count == 0)
                    {
                        continue;
                    }

                    FranchiseDto franchiseDto = new()
                    {
                        Name = titles.OrderBy(x => x.StartDate).First().Name,
                        Score = titles.Sum(x => x.Score * Convert.ToDecimal(Math.Log(x.ScoredUsersCount + 1)))
                                    / titles.Sum(x => Convert.ToDecimal(Math.Log(x.ScoredUsersCount + 1))),
                        Titles = titles
                    };

                    var franchiseDb = await _franchiseRepository.GetOrCreateAsync(franchiseDto, cancellationToken);
                    Debug.WriteLine($"\nFranchise create: {franchiseDb.Id} - {franchiseDb.Name}\n");

                    foreach (var title in titles)
                    {
                        title.Franchise = franchiseDb;
                        await _titleRepository.GetOrCreateAsync(title, cancellationToken);
                    }
                }

                await Task.Delay(TimeSpan.FromSeconds(5), cancellationToken);
            }
        }

        private static async Task<string> GetHtmlStringByUrlAsync(HttpClient httpClient, string url, CancellationToken cancellationToken = default)
        {
            using var response = await httpClient.GetAsync(url, cancellationToken);
            response.EnsureSuccessStatusCode();
            var html = await response.Content.ReadAsStringAsync(cancellationToken);
            return WebUtility.HtmlDecode(html);
        }

        private async Task ParsingTitleAsync(string url, ICollection<TitleDto> titles, HttpClient httpClient, CancellationToken cancellationToken = default)
        {
            if (titles.Any(x => x.Url == url))
            {
                return;
            }

            Debug.WriteLine(url);

            var html = await GetHtmlStringByUrlAsync(httpClient, url, cancellationToken);
            var docHtml = new HtmlDocument();
            docHtml.LoadHtml(html);

            var scoreNode = docHtml.DocumentNode.SelectSingleNode(".//div[contains(@class,'score-label')]");
            if (scoreNode.InnerText == "N/A")
            {
                throw new AnimeScoreNotFoundException("Found a title with an N/A score");
            }

            var nameNode = docHtml.DocumentNode.SelectSingleNode(".//h1[contains(@class, 'title-name')]/strong");
            var englishNode = docHtml.DocumentNode.SelectSingleNode(".//p[contains(@class,'title-english')]");
            var scoredUsersCountNode = docHtml.DocumentNode.SelectSingleNode(".//span[contains(@itemprop,'ratingCount')]");

            TitleDto title = new()
            {
                Name = nameNode.InnerText,
                Url = url,
                EnglishName = englishNode?.InnerText ?? nameNode.InnerText,
                Score = Convert.ToDecimal(scoreNode.InnerText, CultureInfo.InvariantCulture),
                ScoredUsersCount = Convert.ToInt32(scoredUsersCountNode.InnerText),
            };

            title.OriginalName = GetNodeValueByKey(docHtml, "Japanese");
            title.Type = Enum.Parse<TitleTypeEnum>(GetNodeValueByKey(docHtml, "Type")!.Replace(' ', '_'));

            if (int.TryParse(GetNodeValueByKey(docHtml, "Episodes"), out int episodes))
            {
                title.Episodes = episodes;
            }

            var aired = GetNodeValueByKey(docHtml, "Aired")!.Split("to");
            string[] formats = { "yyyy", "MMM d, yyyy", "MMM dd, yyyy", "MMM yyyy" };
            if (DateTime.TryParseExact(aired[0].Trim(), formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime date))
            {
                title.StartDate = date;

                if (aired.Length == 2)
                {
                    if (DateTime.TryParseExact(aired[1].Trim(), formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime date2))
                    {
                        title.EndDate = date2;
                    }
                }
            }

            title.Studios = await ParseIdNameItemsAsync(docHtml, _studioRepository, "Studio", cancellationToken);
            title.Genres = await ParseIdNameItemsAsync(docHtml, _genreRepository, "Genre", cancellationToken);
            title.Themes = await ParseIdNameItemsAsync(docHtml, _themeRepository, "Theme", cancellationToken);
            title.Demographics = await ParseIdNameItemsAsync(docHtml, _demographicRepository, "Demographic", cancellationToken);

            var source = GetNodeValueByKey(docHtml, "Source")!;
            title.Source = await _sourceRepository.GetOrCreateAsync(new IdNameDto() { Name = source }, cancellationToken);

            /*var fullStoryNodes = docHtml.DocumentNode.SelectNodes("//div[contains(@class, 'related-entries')]//tr[td[contains(., 'Full Story:')]]");
            if (fullStoryNodes is not null)
            {
                await _titleRepository.GetOrCreateAsync(title, cancellationToken);
                return;
            }*/

            var allRelatedNodes = docHtml.DocumentNode.SelectNodes("//div[contains(@class, 'related-entries')]//td[@class='ar fw-n borderClass nowrap' " +
                "and normalize-space()!='Character:' and normalize-space()!='Alternative Setting:' and normalize-space()!='Other:' and normalize-space()!='Parent Story:'] /following-sibling::td//a");
            //var parentStoryNode = docHtml.DocumentNode.SelectSingleNode("//div[contains(@class, 'related-entries')]//tr[td[contains(., 'Parent Story:')]]//ul/li/a/@href");
            var sequelsNodes = docHtml.DocumentNode.SelectNodes("//div[contains(@class, 'relation') and (contains(., 'Prequel') or contains(., 'Sequel'))]/following-sibling::div[contains(@class, 'title')]/a");

            /*if (sequelsNodes is null && parentStoryNode is not null
                && !await IsSpinOffFromParentStoryAsync(httpClient, url, parentStoryNode.GetAttributeValue("href", ""), cancellationToken))
            {
                await _titleRepository.GetOrCreateAsync(title, cancellationToken);
                return;
            }*/

            titles.Add(title);

            var allNods = (allRelatedNodes as IEnumerable<HtmlNode> ?? [])
                .Concat(sequelsNodes as IEnumerable<HtmlNode> ?? []);

            foreach (var node in allNods)
            {
                try
                {
                    var sequelUrl = node.GetAttributeValue("href", "");
                    await ParsingTitleAsync(sequelUrl, titles, httpClient, cancellationToken);
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"Error sequels: {ex.Message}");
                    continue;
                }
            }
        }

        private static string? GetNodeValueByKey(HtmlDocument docHtml, string key)
        {
            var episodesNode = docHtml.DocumentNode.SelectSingleNode($"//div[span[contains(., '{key}')]]/a/text() |  //div[span[contains(., '{key}')]]/text()[normalize-space()]");
            return episodesNode?.InnerText.Trim();
        }

        private static async Task<List<IdNameDto>> ParseIdNameItemsAsync(HtmlDocument docHtml,
                                                                         IBaseRepository<IdNameDto> repository,
                                                                         string key,
                                                                         CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(repository);

            var episodesNode = docHtml.DocumentNode.SelectNodes($"//div[span[contains(text(), '{key}')]]/a/text()");
            if (episodesNode is null)
            {
                return [];
            }

            var names = episodesNode.Select(x => x.InnerText.Trim())
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Distinct(StringComparer.OrdinalIgnoreCase).ToList();

            List<IdNameDto> results = new(names.Count);
            foreach (var name in names)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var dto = new IdNameDto() { Name = name };
                var saved = await repository.GetOrCreateAsync(dto, cancellationToken).ConfigureAwait(false);
                results.Add(saved);
            }

            return results;
        }

        private static async Task<bool> IsSpinOffFromParentStoryAsync(HttpClient httpClient,
                                                                      string url,
                                                                      string urlParentStory,
                                                                      CancellationToken cancellationToken = default)
        {
            var html = await GetHtmlStringByUrlAsync(httpClient, urlParentStory, cancellationToken);
            var docHtml = new HtmlDocument();
            docHtml.LoadHtml(html);

            var spinOff = docHtml.DocumentNode.SelectSingleNode($"//table[@class='entries-table']//tr[td[contains(text(),'Spin-Off:')]]//ul[@class='entries']/li/a[@href='{url}']");

            return spinOff is not null;
        }
    }
}
