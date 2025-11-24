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
    public class TopParser(
        [FromKeyedServices("demographic")] IBaseRepository<IdNameDto> demographicRepository,
        [FromKeyedServices("franchise")] IBaseRepository<FranchiseDto> franchiseRepository,
        [FromKeyedServices("genre")] IBaseRepository<IdNameDto> genreRepository,
        [FromKeyedServices("source")] IBaseRepository<IdNameDto> sourceRepository,
        [FromKeyedServices("studio")] IBaseRepository<IdNameDto> studioRepository,
        [FromKeyedServices("theme")] IBaseRepository<IdNameDto> themeRepository,
        ITitleRepository titleRepository)
    {
        private int _limit = 0;
        private readonly string _url = "https://myanimelist.net/topanime.php?limit=";
        private readonly IBaseRepository<IdNameDto> _demographicRepository = demographicRepository;
        private readonly IBaseRepository<FranchiseDto> _franchiseRepository = franchiseRepository;
        private readonly IBaseRepository<IdNameDto> _genreRepository = genreRepository;
        private readonly IBaseRepository<IdNameDto> _sourceRepository = sourceRepository;
        private readonly IBaseRepository<IdNameDto> _studioRepository = studioRepository;
        private readonly IBaseRepository<IdNameDto> _themeRepository = themeRepository;
        private readonly ITitleRepository _titleRepository = titleRepository;

        public async Task StartAsync(CancellationToken ct = default)
        {
            using var httpClient = new HttpClient();
            httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (compatible; Bot/1.0)");
            var xpath = ".//table[@class='top-ranking-table']/tr/td/div/div/h3/a";

            for (_limit = 0; ; _limit += 50)
            {
                using var doc = await httpClient.GetAsync(_url + _limit.ToString(), ct);

                if (!doc.IsSuccessStatusCode)
                {
                    Debug.WriteLine($"Request failed: {(int)doc.StatusCode} {doc.ReasonPhrase}");
                    await Task.Delay(TimeSpan.FromSeconds(5), ct);
                    continue;
                }

                var html = await doc.Content.ReadAsStringAsync(ct);
                var docHtml = new HtmlDocument();
                docHtml.LoadHtml(html);


                var nodes = docHtml.DocumentNode.SelectNodes(xpath);

                if (nodes == null || nodes.Count == 0)
                {
                    Debug.WriteLine("No matching nodes found");
                    await Task.Delay(TimeSpan.FromSeconds(5), ct);
                    continue;
                }

                var urls = nodes.Select(x => x.GetAttributeValue("href", string.Empty));

                foreach (var url in urls)
                {
                    ct.ThrowIfCancellationRequested();

                    if (await _titleRepository.IsUrlExistsAsync(url, ct))
                    {
                        continue;
                    }

                    List<TitleDto> titles = [];

                    await ParsingTitleAsync(url, titles, httpClient, ct);
                    await Task.Delay(TimeSpan.FromSeconds(5), ct);

                    if (titles.Count == 0)
                    {
                        continue;
                    }

                    FranchiseDto franchiseDto = new()
                    {
                        Name = titles.OrderBy(x => x.StartDate).First().Name,
                        Score = titles.Sum(x => x.Score) / titles.Count,
                        Titles = titles
                    };

                    var franchiseDb = await _franchiseRepository.GetOrCreateAsync(franchiseDto, ct);

                    foreach (var title in titles)
                    {
                        title.Franchise = franchiseDb;
                        await _titleRepository.GetOrCreateAsync(title, ct);
                    }
                }

                await Task.Delay(TimeSpan.FromSeconds(5), ct);
            }
        }

        private async Task ParsingTitleAsync(string url, ICollection<TitleDto> titles, HttpClient httpClient, CancellationToken ct)
        {
            if (titles.Any(x => x.Url == url))
            {
                return;
            }

            Debug.WriteLine(url);

            using var doc = await httpClient.GetAsync(url, ct);

            if (!doc.IsSuccessStatusCode)
            {
                Debug.WriteLine($"Request title page failed: {(int)doc.StatusCode} {doc.ReasonPhrase}");
                return;
            }

            var html = WebUtility.HtmlDecode(await doc.Content.ReadAsStringAsync(ct));
            var docHtml = new HtmlDocument();
            docHtml.LoadHtml(html);

            var scoreNode = docHtml.DocumentNode.SelectSingleNode(".//div[contains(@class,'score-label')]");
            if (scoreNode.InnerText == "N/A")
            {
                throw new Exception("Found a title with an N/A score");
            }

            var nameNode = docHtml.DocumentNode.SelectSingleNode(".//h1[contains(@class, 'title-name')]/strong");
            var englishNode = docHtml.DocumentNode.SelectSingleNode(".//p[contains(@class,'title-english')]");
            var scoredUsersCountNode = docHtml.DocumentNode.SelectSingleNode(".//span[contains(@itemprop,'ratingCount')]");

            var nodes = docHtml.DocumentNode.SelectNodes(".//div[@class='spaceit_pad']");

            TitleDto title = new()
            {
                Name = nameNode.InnerText,
                Url = url,
                EnglishName = englishNode?.InnerText ?? nameNode.InnerText,
                Score = Convert.ToDecimal(scoreNode.InnerText, CultureInfo.InvariantCulture),
                ScoredUsersCount = Convert.ToInt32(scoredUsersCountNode.InnerText),
            };

            var StatusNode = nodes.First(x => x.InnerText.Contains("Status:"));
            if (StatusNode.InnerText.Contains("Currently Airing"))
            {
                return;
            }

            var japanesNode = nodes.FirstOrDefault(x => x.InnerText.Contains("Japanese:"));
            title.JapaneseName = japanesNode?.InnerText.Split(':')[1].Trim();

            var typeNode = nodes.First(x => x.InnerText.Contains("Type:"));
            title.Type = Enum.Parse<TitleTypeEnum>(typeNode.InnerText.Split(':')[1].Trim().Replace(' ', '_'));

            var episodesNode = nodes.First(x => x.InnerText.Contains("Episodes:"));
            title.Episodes = Convert.ToInt32(episodesNode.InnerText.Split(':')[1].Trim());

            var airedNode = nodes.First(x => x.InnerText.Contains("Aired:"));
            var aired = airedNode.InnerText.Split(':')[1].Split("to");

            string[] formats = { "yyyy", "MMM d, yyyy", "MMM dd, yyyy", "MMM yyyy" };
            if (DateTime.TryParseExact(aired[0].Trim(), formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime date))
            {
                title.StartDate = date;
            }
            else
            {
                throw new FormatException($"Could not parse start date from aired string: '{aired[0].Trim()}'");
            }

            if (aired.Length == 2)
            {
                if (DateTime.TryParseExact(aired[1].Trim(), formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime date2))
                {
                    title.EndDate = date2;
                }
                else
                {
                    throw new FormatException($"Could not parse end date from aired string: '{aired[1].Trim()}'");
                }
            }

            title.Studios = await ParseIdNameItemsAsync(nodes, _studioRepository, ["Studios:", "Studio:"], ct);
            title.Genres = await ParseIdNameItemsAsync(nodes, _genreRepository, ["Genres:", "Genre:"], ct);
            title.Themes = await ParseIdNameItemsAsync(nodes, _themeRepository, ["Themes:", "Theme:"], ct);
            title.Demographics = await ParseIdNameItemsAsync(nodes, _demographicRepository, ["Demographic:"], ct);

            var sourceNode = nodes.First(x => x.InnerText.Contains("Source:"));
            var source = sourceNode.InnerText.Split(":")[1].Trim();
            title.Source = await _sourceRepository.GetOrCreateAsync(new IdNameDto() { Name = source }, ct);

            titles.Add(title);

            var sequelNodes = docHtml.DocumentNode.SelectNodes("//div[contains(@class, 'relation') and contains(text(), 'Sequel')]/following-sibling::div[contains(@class, 'title')]/a");
            if (sequelNodes is not null)
            {
                foreach (var sequelNode in sequelNodes)
                {
                    try
                    {
                        var sequelUrl = sequelNode.GetAttributeValue("href", "");
                        await ParsingTitleAsync(sequelUrl, titles, httpClient, ct);
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine($"Error sequel: {ex}");
                        continue;
                    }
                }
            }

            var prequelNodes = docHtml.DocumentNode.SelectNodes("//div[contains(@class, 'relation') and contains(text(), 'Prequel')]/following-sibling::div[contains(@class, 'title')]/a");
            if (prequelNodes is not null)
            {
                foreach (var prequelNode in prequelNodes)
                {
                    try
                    {
                        var prequelUrl = prequelNode.GetAttributeValue("href", "");
                        await ParsingTitleAsync(prequelUrl, titles, httpClient, ct);
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine($"Error sequel: {ex}");
                        continue;
                    }
                }
            }
        }

        private static async Task<List<IdNameDto>> ParseIdNameItemsAsync(HtmlNodeCollection? nodes,
                                                                         IBaseRepository<IdNameDto> repository,
                                                                         string[] searchFilters,
                                                                         CancellationToken ct)
        {
            if (nodes is null || searchFilters is null || searchFilters.Length == 0)
            {
                return [];
            }

            ArgumentNullException.ThrowIfNull(repository);

            var foundNode = nodes?.FirstOrDefault(
                x => searchFilters.Any(
                    key => x.InnerText.Contains(key, StringComparison.OrdinalIgnoreCase)));

            if (foundNode is null)
            {
                return [];
            }

            var linkNodes = foundNode.SelectNodes(".//a");
            if (linkNodes is null)
            {
                return [];
            }

            var names = linkNodes.Select(x => x.InnerText.Trim())
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Distinct(StringComparer.OrdinalIgnoreCase).ToList();

            List<IdNameDto> results = new(names.Count);
            foreach (var name in names)
            {
                ct.ThrowIfCancellationRequested();
                var dto = new IdNameDto() { Name = name };
                var saved = await repository.GetOrCreateAsync(dto, ct).ConfigureAwait(false);
                results.Add(saved);
            }

            return results;
        }
    }
}
