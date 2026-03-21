using Xunit;
using OptimalyTrading.ServiceLayer.Mock;
using OptimalyTrading.Domain.Interfaces;
using OptimalyTrading.DTO;

namespace tests.OptimalyTrading.Tests.ServiceLayer
{
    public class MockSignalServiceTests : IDisposable
    {
        private readonly ISignalService _service;

        public MockSignalServiceTests()
        {
            _service = new MockSignalService();
        }

        [Fact]
        public async Task GetStatistics_ReturnsValidData()
        {
            // Arrange & Act
            var stats = await _service.GetStatistics();

            // Assert
            Assert.NotNull(stats);
            Assert.True(stats.TotalSignals > 0, "Total signals should be greater than 0");
            Assert.True(stats.HitRate >= 0 && stats.HitRate <= 100, "Hit rate should be between 0 and 100");
            Assert.NotNull(stats.AvgReturn);
            Assert.NotNull(stats.SharpeRatio);
        }

        [Fact]
        public async Task GetPerformanceData_Returns12Months()
        {
            // Arrange & Act
            var performance = await _service.GetPerformanceData();

            // Assert
            Assert.NotNull(performance);
            Assert.Equal(12, performance.Months.Count, "Should have 12 months");
            Assert.Equal(12, performance.TotalReturns.Count, "Should have 12 return values");
            Assert.Equal(12, performance.ScreenReturns.Count, "Should have 12 screen return entries");
        }

        [Fact]
        public async Task GetHistory_NoFilters_Returns50Records()
        {
            // Arrange & Act
            var result = await _service.GetHistory(new SignalHistoryFilterDto());

            // Assert
            Assert.NotNull(result);
            Assert.Equal(50, result.Items.Count, "Should return 50 records by default");
            Assert.Equal(1, result.CurrentPage);
            Assert.Equal(50, result.PageSize);
            Assert.Equal(1, result.TotalPages);
        }

        [Fact]
        public async Task GetHistory_FilterByScreen_ReturnsFiltered()
        {
            // Arrange
            var filter = new SignalHistoryFilterDto { ScreenType = "Fallen Angel" };

            // Act
            var result = await _service.GetHistory(filter);

            // Assert
            Assert.NotNull(result);
            Assert.True(result.Items.All(s => s.ScreenType == "Fallen Angel"), "All results should be Fallen Angel");
        }

        [Fact]
        public async Task GetHistory_FilterByDateRange_ReturnsFiltered()
        {
            // Arrange
            var filter = new SignalHistoryFilterDto
            {
                DateFrom = new DateTime(2025, 1, 1),
                DateTo = new DateTime(2025, 1, 31)
            };

            // Act
            var result = await _service.GetHistory(filter);

            // Assert
            Assert.NotNull(result);
            foreach (var signal in result.Items)
            {
                var signalDate = signal.EntryDateTime.Date;
                Assert.True(signalDate >= filter.DateFrom && signalDate <= filter.DateTo,
                    $"Signal date {signalDate} should be in range [{filter.DateFrom} - {filter.DateTo}]");
            }
        }

        [Fact]
        public async Task GetHistory_SortByReturn_ReturnsSorted()
        {
            // Arrange
            var filter = new SignalHistoryFilterDto { SortColumn = "returnPercent", SortDirection = "desc" };

            // Act
            var result = await _service.GetHistory(filter);

            // Assert
            Assert.NotNull(result);
            for (int i = 0; i < result.Items.Count - 1; i++)
            {
                Assert.True(result.Items[i].ReturnPercent >= result.Items[i + 1].ReturnPercent,
                    "Results should be sorted by return percent descending");
            }
        }

        [Fact]
        public async Task GetHistory_Pagination_ReturnsCorrectPage()
        {
            // Arrange
            var filter = new SignalHistoryFilterDto { CurrentPage = 2, PageSize = 10 };

            // Act
            var result = await _service.GetHistory(filter);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(2, result.CurrentPage);
            Assert.Equal(10, result.PageSize);
            Assert.Equal(5, result.TotalPages); // 50 items / 10 per page = 5 pages
            Assert.Equal(10, result.Items.Count);
        }

        public void Dispose()
        {
            // Cleanup if needed
        }
    }
}