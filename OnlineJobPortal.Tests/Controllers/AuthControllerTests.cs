using AutoMapper;
using MediatR;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Logging;
using Moq;
using OnlineJobPortal.Application.Contracts.Identity;
using OnlineJobPortal.Application.Interfaces;
using OnlineJobPortal.Application.Models.Identity;
using OnlineJobPortal.Application.Responses;
using OnlineJobPortal.Domain.Enums;
using OnlineJobPortal.Presentation.Controllers;
using System;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

public class AuthControllerTests
{
	private readonly Mock<IAuthService> _authServiceMock;
	private readonly Mock<ICurrentUserService> _currentUserServiceMock;
	private readonly Mock<IMapper> _mapperMock;
	private readonly Mock<IMediator> _mediatorMock;
	private readonly Mock<IWebHostEnvironment> _envMock;
	private readonly Mock<IUploadService> _uploadServiceMock;
	private readonly Mock<ILogger<AuthController>> _loggerMock;

	private readonly HttpClient _httpClient;
	private readonly AuthController _controller;

	// CONSTRUCTOR CỦA CLASS TEST
	public AuthControllerTests()
	{
		_authServiceMock = new Mock<IAuthService>();
		_currentUserServiceMock = new Mock<ICurrentUserService>();
		_mapperMock = new Mock<IMapper>();
		_mediatorMock = new Mock<IMediator>();
		_envMock = new Mock<IWebHostEnvironment>();
		_uploadServiceMock = new Mock<IUploadService>();
		_loggerMock = new Mock<ILogger<AuthController>>();

		// dùng handler fake để tránh call network ngoài ý muốn
		_httpClient = new HttpClient(new FakeHttpMessageHandler());

		_controller = new AuthController(
			_loggerMock.Object,
			_httpClient,
			_currentUserServiceMock.Object,
			_authServiceMock.Object,
			_mapperMock.Object,
			_mediatorMock.Object,
			_envMock.Object,
			_uploadServiceMock.Object
		);

		// Setup HttpContext + TempData để test SuccessMessage (TempData)
		var httpContext = new DefaultHttpContext();
		_controller.ControllerContext = new ControllerContext { HttpContext = httpContext };

		var tempDataProvider = new Mock<ITempDataProvider>();
		_controller.TempData = new TempDataDictionary(httpContext, tempDataProvider.Object);
	}

	// =====================================================
	// LOGIN - SUCCESS CASES
	// =====================================================

	[Fact]
	public async Task Login_Success_Candidate_RedirectToHome()
	{
		var request = new AuthRequest();
		_controller.ModelState.Clear();

		_authServiceMock
			.Setup(x => x.LoginAsync(request))
			.Returns(Task.FromResult(new ApiResponse
			{
				Success = true,
				Data = UserType.Candidate
			}));

		var result = await _controller.Login(request);

		var redirect = Assert.IsType<RedirectToActionResult>(result);
		Assert.Equal("Index", redirect.ActionName);
		Assert.Equal("Home", redirect.ControllerName);
		Assert.Null(redirect.RouteValues);
	}

	[Fact]
	public async Task Login_Success_Employer_RedirectToEmployerArea()
	{
		var request = new AuthRequest();
		_controller.ModelState.Clear();

		_authServiceMock
			.Setup(x => x.LoginAsync(request))
			.Returns(Task.FromResult(new ApiResponse
			{
				Success = true,
				Data = UserType.Employer
			}));

		var result = await _controller.Login(request);

		var redirect = Assert.IsType<RedirectToActionResult>(result);
		Assert.Equal("Index", redirect.ActionName);
		Assert.Equal("Home", redirect.ControllerName);
		Assert.Equal("Employer", redirect.RouteValues["area"]);
	}

	[Fact]
	public async Task Login_Success_Admin_RedirectToAdminArea()
	{
		var request = new AuthRequest();
		_controller.ModelState.Clear();

		_authServiceMock
			.Setup(x => x.LoginAsync(request))
			.Returns(Task.FromResult(new ApiResponse
			{
				Success = true,
				Data = UserType.Admin
			}));

		var result = await _controller.Login(request);

		var redirect = Assert.IsType<RedirectToActionResult>(result);
		Assert.Equal("Index", redirect.ActionName);
		Assert.Equal("Home", redirect.ControllerName);
		Assert.Equal("Admin", redirect.RouteValues["area"]);
	}

	// =====================================================
	// LOGIN - FAIL CASES
	// =====================================================

	[Fact]
	public async Task Login_ModelStateInvalid_ReturnView_AndNotCallService()
	{
		var request = new AuthRequest();

		_controller.ModelState.AddModelError("Email", "Required");

		var result = await _controller.Login(request);

		Assert.IsType<ViewResult>(result);

		_authServiceMock.Verify(
			x => x.LoginAsync(It.IsAny<AuthRequest>()),
			Times.Never
		);

		Assert.Equal("Vui lòng kiểm tra lại thông tin đăng nhập.", _controller.ViewBag.ErrorMessage);
	}

	[Fact]
	public async Task Login_ServiceReturnFail_ReturnView_WithErrorMessage()
	{
		var request = new AuthRequest();
		_controller.ModelState.Clear();

		_authServiceMock
			.Setup(x => x.LoginAsync(request))
			.Returns(Task.FromResult(new ApiResponse { Success = false }));

		var result = await _controller.Login(request);

		Assert.IsType<ViewResult>(result);
		Assert.Equal("Vui lòng kiểm tra lại thông tin đăng nhập.", _controller.ViewBag.ErrorMessage);
	}

	[Fact]
	public async Task Login_InvalidUserType_ReturnView_WithErrorMessage()
	{
		var request = new AuthRequest();
		_controller.ModelState.Clear();

		// Data không match UserType => rơi vào default => throw => catch => View
		_authServiceMock
			.Setup(x => x.LoginAsync(request))
			.Returns(Task.FromResult(new ApiResponse
			{
				Success = true,
				Data = "InvalidRole"
			}));

		var result = await _controller.Login(request);

		Assert.IsType<ViewResult>(result);
		Assert.Equal("Vui lòng kiểm tra lại thông tin đăng nhập.", _controller.ViewBag.ErrorMessage);
	}

	[Fact]
	public async Task Login_ServiceThrowException_ReturnView_WithErrorMessage()
	{
		var request = new AuthRequest();
		_controller.ModelState.Clear();

		_authServiceMock
			.Setup(x => x.LoginAsync(request))
			.Returns(Task.FromException<ApiResponse>(new Exception("boom")));

		var result = await _controller.Login(request);

		Assert.IsType<ViewResult>(result);
		Assert.Equal("Vui lòng kiểm tra lại thông tin đăng nhập.", _controller.ViewBag.ErrorMessage);
	}

	// =====================================================
	// REGISTER - SUCCESS
	// =====================================================

	[Fact]
	public async Task Register_Success_RedirectToLogin_AndSetSuccessMessage()
	{
		var request = new RegistrationRequest();
		_controller.ModelState.Clear();

		_authServiceMock
			.Setup(x => x.RegisterAsync(request))
			.Returns(Task.FromResult(new ApiResponse { Success = true }));

		var result = await _controller.Register(request);

		var redirect = Assert.IsType<RedirectToActionResult>(result);
		Assert.Equal("Login", redirect.ActionName);

		// ✅ Unit test nên check property (vì filter TempData không chạy)
		Assert.Equal("Đăng ký ứng viên thành công", _controller.SuccessMessage);
	}


	// =====================================================
	// REGISTER - FAIL CASES
	// =====================================================

	[Fact]
	public async Task Register_ModelStateInvalid_ReturnView_AndNotCallService()
	{
		var request = new RegistrationRequest();

		_controller.ModelState.AddModelError("Email", "Required");

		var result = await _controller.Register(request);

		Assert.IsType<ViewResult>(result);

		_authServiceMock.Verify(
			x => x.RegisterAsync(It.IsAny<RegistrationRequest>()),
			Times.Never
		);

		Assert.Equal("Vui lòng kiểm tra lại thông tin đăng ký.", _controller.ViewBag.ErrorMessage);
	}

	[Fact]
	public async Task Register_EmailAlreadyExist_ReturnViewWithMessage()
	{
		var request = new RegistrationRequest();
		_controller.ModelState.Clear();

		_authServiceMock
			.Setup(x => x.RegisterAsync(request))
			.Returns(Task.FromResult(new ApiResponse
			{
				Success = false,
				Message = "UserName already exist!"
			}));

		var result = await _controller.Register(request);

		Assert.IsType<ViewResult>(result);
		Assert.Equal("Địa chỉ email đã được sử dụng.", _controller.ViewBag.ErrorMessage);
	}

	[Fact]
	public async Task Register_ServiceFail_ReturnView_WithGenericError()
	{
		var request = new RegistrationRequest();
		_controller.ModelState.Clear();

		_authServiceMock
			.Setup(x => x.RegisterAsync(request))
			.Returns(Task.FromResult(new ApiResponse
			{
				Success = false,
				Message = "Unknown error"
			}));

		var result = await _controller.Register(request);

		Assert.IsType<ViewResult>(result);
		Assert.Equal("Vui lòng kiểm tra lại thông tin đăng ký.", _controller.ViewBag.ErrorMessage);
	}

	[Fact]
	public async Task Register_ServiceThrowException_ReturnView_WithGenericError()
	{
		var request = new RegistrationRequest();
		_controller.ModelState.Clear();

		_authServiceMock
			.Setup(x => x.RegisterAsync(request))
			.Returns(Task.FromException<ApiResponse>(new Exception("boom")));

		var result = await _controller.Register(request);

		Assert.IsType<ViewResult>(result);
		Assert.Equal("Vui lòng kiểm tra lại thông tin đăng ký.", _controller.ViewBag.ErrorMessage);
	}

	// =====================================================
	// Fake Http handler
	// =====================================================
	private sealed class FakeHttpMessageHandler : HttpMessageHandler
	{
		protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
			=> Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
	}
}
