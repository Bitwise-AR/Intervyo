using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using SubscriptionService.Controllers;
using SubscriptionService.DTOs;
using SubscriptionService.Services;
using Xunit;

namespace SubscriptionService.Tests;

public class SubscriptionControllerTests
{
    private readonly Mock<ISubscriptionService> _serviceMock;
    private readonly Mock<ILogger<SubscriptionController>> _loggerMock;
    private readonly SubscriptionController _controller;

    public SubscriptionControllerTests()
    {
        _serviceMock = new Mock<ISubscriptionService>();
        _loggerMock = new Mock<ILogger<SubscriptionController>>();
        _controller = new SubscriptionController(_serviceMock.Object, _loggerMock.Object);
    }

    [Fact]
    public async Task GetPlans_ReturnsOkResult_WithPlanList()
    {
        // Arrange
        var plans = new List<PlanDto> { new PlanDto { Id = Guid.NewGuid(), Name = "Pro" } };
        _serviceMock.Setup(s => s.GetPlansAsync()).ReturnsAsync(plans);

        // Act
        var result = await _controller.GetPlans();

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var returnedPlans = Assert.IsType<List<PlanDto>>(okResult.Value);
        Assert.Single(returnedPlans);
    }

    [Fact]
    public async Task Subscribe_ValidRequest_ReturnsCreated()
    {
        // Arrange
        var request = new SubscribeRequest { UserId = Guid.NewGuid(), PlanId = Guid.NewGuid(), Email = "test@test.com" };
        var subscriptionDto = new SubscriptionDto { Id = Guid.NewGuid(), UserId = request.UserId, Plan = new PlanDto { Id = request.PlanId } };
        _serviceMock.Setup(s => s.SubscribeAsync(It.IsAny<SubscribeRequest>())).ReturnsAsync(subscriptionDto);

        // Act
        var result = await _controller.Subscribe(request);

        // Assert
        var createdResult = Assert.IsType<CreatedResult>(result.Result);
        var returnedSub = Assert.IsType<SubscriptionDto>(createdResult.Value);
        Assert.Equal(request.PlanId, returnedSub.Plan.Id);
    }

    [Fact]
    public async Task CancelSubscription_ValidRequest_ReturnsOk()
    {
        // Arrange
        var request = new CancelSubscriptionRequest { UserId = Guid.NewGuid() };
        _serviceMock.Setup(s => s.CancelSubscriptionAsync(It.IsAny<CancelSubscriptionRequest>())).Returns(Task.CompletedTask);

        // Act
        var result = await _controller.CancelSubscription(request);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        Assert.NotNull(okResult.Value);
    }
}
