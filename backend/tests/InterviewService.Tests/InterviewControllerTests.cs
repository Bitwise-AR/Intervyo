using System;
using System.Threading.Tasks;
using InterviewService.Controllers;
using InterviewService.DTOs;
using InterviewService.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace InterviewService.Tests;

public class InterviewControllerTests
{
    private readonly Mock<IInterviewService> _serviceMock;
    private readonly Mock<ILogger<InterviewController>> _loggerMock;
    private readonly InterviewController _controller;

    public InterviewControllerTests()
    {
        _serviceMock = new Mock<IInterviewService>();
        _loggerMock = new Mock<ILogger<InterviewController>>();
        _controller = new InterviewController(_serviceMock.Object, _loggerMock.Object);
    }

    [Fact]
    public async Task CreateSession_ValidRequest_ReturnsCreatedAtAction()
    {
        // Arrange
        var request = new CreateSessionRequest { UserId = Guid.NewGuid(), TopicName = "Mock Topic" };
        var sessionDto = new SessionDto { Id = Guid.NewGuid(), UserId = request.UserId };
        _serviceMock.Setup(s => s.CreateSessionAsync(It.IsAny<CreateSessionRequest>())).ReturnsAsync(sessionDto);

        // Act
        var result = await _controller.CreateSession(request);

        // Assert
        var createdResult = Assert.IsType<CreatedAtActionResult>(result.Result);
        var returnedSession = Assert.IsType<SessionDto>(createdResult.Value);
        Assert.Equal(sessionDto.Id, returnedSession.Id);
    }

    [Fact]
    public async Task GetSession_ExistingId_ReturnsOkResult()
    {
        // Arrange
        var sessionId = Guid.NewGuid();
        var sessionDto = new SessionDto { Id = sessionId, UserId = Guid.NewGuid() };
        _serviceMock.Setup(s => s.GetSessionByIdAsync(sessionId)).ReturnsAsync(sessionDto);

        // Act
        var result = await _controller.GetSession(sessionId);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var returnedSession = Assert.IsType<SessionDto>(okResult.Value);
        Assert.Equal(sessionId, returnedSession.Id);
    }

    [Fact]
    public async Task SubmitResponse_ValidRequest_ReturnsCreated()
    {
        // Arrange
        var sessionId = Guid.NewGuid();
        var request = new SubmitResponseRequest { QuestionId = Guid.NewGuid(), ResponseText = "Mock Answer" };
        var responseDto = new InterviewResponseDto { Id = Guid.NewGuid(), QuestionId = Guid.NewGuid(), ResponseText = "Mock Answer" };
        _serviceMock.Setup(s => s.SubmitResponseAsync(sessionId, It.IsAny<SubmitResponseRequest>())).ReturnsAsync(responseDto);

        // Act
        var result = await _controller.SubmitResponse(sessionId, request);

        // Assert
        var createdResult = Assert.IsType<CreatedResult>(result.Result);
        var returnedResponse = Assert.IsType<InterviewResponseDto>(createdResult.Value);
        Assert.Equal("Mock Answer", returnedResponse.ResponseText);
    }

    [Fact]
    public async Task GenerateCustomSession_ValidRequest_ReturnsCreatedAtAction()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var fileMock = new Mock<Microsoft.AspNetCore.Http.IFormFile>();
        var content = "Mock Resume Content";
        var fileName = "resume.txt";
        var ms = new System.IO.MemoryStream();
        var writer = new System.IO.StreamWriter(ms);
        writer.Write(content);
        writer.Flush();
        ms.Position = 0;
        fileMock.Setup(_ => _.OpenReadStream()).Returns(ms);
        fileMock.Setup(_ => _.FileName).Returns(fileName);
        fileMock.Setup(_ => _.Length).Returns(ms.Length);

        var request = new CreateCustomSessionRequest { TargetRole = "Software Engineer", Resume = fileMock.Object };
        var sessionDto = new SessionDto { Id = Guid.NewGuid(), UserId = userId, TopicName = "Custom Mock Interview: Software Engineer" };
        
        _serviceMock.Setup(s => s.CreateCustomSessionAsync(userId, request.TargetRole, It.IsAny<string>())).ReturnsAsync(sessionDto);

        // Act
        var result = await _controller.GenerateCustomSession(request, userId);

        // Assert
        var createdResult = Assert.IsType<CreatedAtActionResult>(result.Result);
        var returnedSession = Assert.IsType<SessionDto>(createdResult.Value);
        Assert.Equal(sessionDto.Id, returnedSession.Id);
        Assert.Contains("Software Engineer", returnedSession.TopicName);
    }
}
