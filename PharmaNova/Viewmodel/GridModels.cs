using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;

namespace PharmaNova.ViewModels
{
    public class GridRequest
    {
        public int Page { get; set; } = 1;
        public int Size { get; set; } = 10;
        public string? Search { get; set; }
        public string? SortField { get; set; }
        public string? SortDir { get; set; }

        public bool IsDesc => string.Equals(SortDir, "desc", StringComparison.OrdinalIgnoreCase);
    }

    public class GridResult<T>
    {
        [JsonPropertyName("last_page")]
        public int LastPage { get; set; }

        [JsonPropertyName("last_row")]
        public int LastRow { get; set; }

        [JsonPropertyName("data")]
        public List<T> Data { get; set; } = new();
    }

    public static class GridExtensions
    {
        public static async Task<GridResult<T>> ToGridResultAsync<T>(this IQueryable<T> query, GridRequest request)
        {
            var size = Math.Clamp(request.Size, 1, 100);
            var total = await query.CountAsync();
            var lastPage = Math.Max(1, (int)Math.Ceiling(total / (double)size));
            var page = Math.Clamp(request.Page, 1, lastPage);

            var data = await query
                .Skip((page - 1) * size)
                .Take(size)
                .ToListAsync();

            return new GridResult<T> { LastPage = lastPage, LastRow = total, Data = data };
        }
    }
}