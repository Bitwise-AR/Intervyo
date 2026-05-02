using System;
using System.Threading.Tasks;
using IdentityService.Controllers;
using IdentityService.DTOs;
using IdentityService.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace IdentityService.Tests;

public class AuthControllerTests
{
    private readonly Mock<IAuthService> _authServiceMock;
    private readonly Mock<ILogger<AuthController>> _loggerMock;
    private readonly AuthController _controller;

    public AuthControllerTests()
    {
        _authServiceMock = new Mock<IAuthService>();
        _loggerMock = new Mock<ILogger<AuthController>>();
        _controller = new AuthController(_authServiceMock.Object, _loggerMock.Object);
    }

    [Fact]
    public async Task Register_ValidRequest_ReturnsCreatedAtActionResult()
    {
        // Arrange
        var request = new RegisterRequest { Email = "test@test.com", Password = "PassWord123!", FullName = "Test User" };
        var response = new AuthResponse { UserId = Guid.NewGuid(), Token = "token", Email = "test@test.com", FullName = "Test User", Roles = new List<string> { "User" } };
        _authServiceMock.Setup(s => s.RegisterAsync(It.IsAny<RegisterRequest>())).ReturnsAsync(response);

        // Act
        var result = await _controller.Register(request);

        // Assert
        var createdAtActionResult = Assert.IsType<CreatedAtActionResult>(result.Result);
        var authResponse = Assert.IsType<AuthResponse>(createdAtActionResult.Value);
        Assert.Equal(response.UserId, authResponse.UserId);
    }

    [Fact]
    public async Task Login_ValidCredentials_ReturnsOkObjectResult()
    {
        // Arrange
        var request = new LoginRequest { Email = "test@test.com", Password = "PassWord123!" };
        var response = new AuthResponse { UserId = Guid.NewGuid(), Token = "token", Email = "test@test.com", FullName = "Test User", Roles = new List<string> { "User" } };
        _authServiceMock.Setup(s => s.LoginAsync(It.IsAny<LoginRequest>())).ReturnsAsync(response);

        // Act
        var result = await _controller.Login(request);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var authResponse = Assert.IsType<AuthResponse>(okResult.Value);
        Assert.Equal("token", authResponse.Token);
    }

    [Fact]
    public async Task ForgotPassword_ValidRequest_ReturnsOk()
    {
        // Arrange
        var request = new ForgotPasswordRequest { Email = "test@test.com" };
        _authServiceMock.Setup(s => s.RequestPasswordResetOtpAsync(It.IsAny<ForgotPasswordRequest>())).Returns(Task.CompletedTask);

        // Act
        var result = await _controller.ForgotPassword(request);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        Assert.NotNull(okResult.Value);
    }
}
