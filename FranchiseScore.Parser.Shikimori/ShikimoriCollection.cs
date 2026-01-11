using FranchiseScore.Data.Interfaces.Repositories;
using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;

namespace FranchiseScore.Parser.Shikimori
{
    public record ShikimoriJsonCollection(string Group, int Linked_id, string Text);

    public sealed class ShikimoriCollection(ITitleRepository titleRepository,
        IFranchiseRepository franchiseRepository)
    {
        private readonly ITitleRepository _titleRepository = titleRepository;
        private readonly IFranchiseRepository _franchiseRepository = franchiseRepository;

        public async Task<IEnumerable<ShikimoriJsonCollection>> CreateJsonCollection(bool saveToFile = false, CancellationToken cancellationToken = default)
        {
            var franchises = await _franchiseRepository.GetAllAsync(cancellationToken);

            List<ShikimoriJsonCollection> jsonCollections = [];

            foreach (var franchise in franchises.OrderByDescending(x => x.Score).Take(500))
            {
                var titles = await _titleRepository.GetTitleDtosByFranchiseDtoAsync(franchise, cancellationToken);

                titles = titles.OrderBy(x => x.StartDate ?? DateTime.MaxValue);

                var linkedId = Convert.ToInt32(titles.OrderByDescending(x => x.Score).ThenBy(x => x.StartDate).First().Url.Split('/')[4]);

                jsonCollections.Add(new ShikimoriJsonCollection("ТОП-500", linkedId, $"{franchise.Score.ToString(CultureInfo.InvariantCulture)}"));
            }

            if (saveToFile)
            {
                var options = new JsonSerializerOptions
                {
                    WriteIndented = true,
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                    Encoder = JavaScriptEncoder.Create(UnicodeRanges.BasicLatin, UnicodeRanges.Cyrillic),
                };

                string jsonString = JsonSerializer.Serialize(jsonCollections, options);
                await File.WriteAllTextAsync("top500.json", jsonString, cancellationToken);
            }

            return jsonCollections;
        }
    }
}
