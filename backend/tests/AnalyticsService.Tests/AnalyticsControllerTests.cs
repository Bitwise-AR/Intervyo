using System;
using System.Threading.Tasks;
using AnalyticsService.Controllers;
using AnalyticsService.DTOs;
using AnalyticsService.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace AnalyticsService.Tests;

public class AnalyticsControllerTests
{
    private readonly Mock<IAnalyticsService> _serviceMock;
    private readonly Mock<ILogger<AnalyticsController>> _loggerMock;
    private readonly AnalyticsController _controller;

    public AnalyticsControllerTests()
    {
        _serviceMock = new Mock<IAnalyticsService>();
        _loggerMock = new Mock<ILogger<AnalyticsController>>();
        _controller = new AnalyticsController(_serviceMock.Object, _loggerMock.Object);
    }

    [Fact]
    public async Task GetPerformance_ExistingUser_ReturnsOkResult()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var perfDto = new UserPerformanceDto { UserId = userId, TotalAttempts = 5, AverageScore = 80 };
        _serviceMock.Setup(s => s.GetPerformanceAsync(userId)).ReturnsAsync(perfDto);

        // Act
        var result = await _controller.GetPerformance(userId);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var returnedDto = Assert.IsType<UserPerformanceDto>(okResult.Value);
        Assert.Equal(5, returnedDto.TotalAttempts);
    }

    [Fact]
    public async Task RecordAttempt_ValidRequest_ReturnsOk()
    {
        // Arrange
        var request = new RecordAttemptRequest { UserId = Guid.NewGuid(), TopicName = "Mock Topic", ScorePercentage = 85 };
        _serviceMock.Setup(s => s.RecordAttemptAsync(It.IsAny<RecordAttemptRequest>())).Returns(Task.CompletedTask);

        // Act
        var result = await _controller.RecordAttempt(request);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        Assert.NotNull(okResult.Value);
    }

    [Fact]
    public async Task LogActivity_ValidRequest_ReturnsOk()
    {
        // Arrange
        var request = new LogActivityRequest { UserId = Guid.NewGuid(), ActivityType = "Login" };
        _serviceMock.Setup(s => s.LogActivityAsync(It.IsAny<LogActivityRequest>())).Returns(Task.CompletedTask);

        // Act
        var result = await _controller.LogActivity(request);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        Assert.NotNull(okResult.Value);
    }
}
