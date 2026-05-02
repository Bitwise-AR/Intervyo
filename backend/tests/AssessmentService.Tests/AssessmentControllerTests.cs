using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AssessmentService.Controllers;
using AssessmentService.DTOs;
using AssessmentService.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace AssessmentService.Tests;

public class AssessmentControllerTests
{
    private readonly Mock<IAssessmentService> _serviceMock;
    private readonly Mock<ILogger<AssessmentController>> _loggerMock;
    private readonly AssessmentController _controller;

    public AssessmentControllerTests()
    {
        _serviceMock = new Mock<IAssessmentService>();
        _loggerMock = new Mock<ILogger<AssessmentController>>();
        _controller = new AssessmentController(_serviceMock.Object, _loggerMock.Object);
    }

    [Fact]
    public async Task GetTopics_ReturnsOkResult_WithTopicsList()
    {
        // Arrange
        var topics = new List<TopicDto> { new TopicDto { Id = Guid.NewGuid(), Name = "C#" } };
        _serviceMock.Setup(s => s.GetTopicsAsync()).ReturnsAsync(topics);

        // Act
        var result = await _controller.GetTopics();

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var returnedTopics = Assert.IsType<List<TopicDto>>(okResult.Value);
        Assert.Single(returnedTopics);
    }

    [Fact]
    public async Task CreateTopic_ValidRequest_ReturnsCreatedAtAction()
    {
        // Arrange
        var request = new CreateTopicRequest { Name = "ASP.NET Core" };
        var topicDto = new TopicDto { Id = Guid.NewGuid(), Name = "ASP.NET Core" };
        _serviceMock.Setup(s => s.CreateTopicAsync(It.IsAny<CreateTopicRequest>())).ReturnsAsync(topicDto);

        // Act
        var result = await _controller.CreateTopic(request);

        // Assert
        var createdResult = Assert.IsType<CreatedAtActionResult>(result.Result);
        var returnedTopic = Assert.IsType<TopicDto>(createdResult.Value);
        Assert.Equal("ASP.NET Core", returnedTopic.Name);
    }

    [Fact]
    public async Task GetQuestions_ValidTopicId_ReturnsOkResult()
    {
        // Arrange
        var topicId = Guid.NewGuid();
        var questions = new List<QuestionDto> { new QuestionDto { Id = Guid.NewGuid(), Text = "What is DI?" } };
        _serviceMock.Setup(s => s.GetQuestionsByTopicAsync(topicId)).ReturnsAsync(questions);

        // Act
        var result = await _controller.GetQuestions(topicId);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        Assert.IsType<List<QuestionDto>>(okResult.Value);
    }
}
