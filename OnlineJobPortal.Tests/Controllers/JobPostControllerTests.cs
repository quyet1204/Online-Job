using AutoMapper;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using OnlineJobPortal.Application.DTOs.JobPostDto;
using OnlineJobPortal.Application.DTOs.LocationDto;
using OnlineJobPortal.Application.Futures.JobPostFeatures.Commands;
using OnlineJobPortal.Application.Futures.LocationFeatures.Commands;
using OnlineJobPortal.Application.Interfaces;
using OnlineJobPortal.Application.Responses;
using OnlineJobPortal.Presentation.Areas.Employer.Controllers;
using OnlineJobPortal.Presentation.Areas.Employer.Models;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

public class JobPostControllerTests
{
	private readonly Mock<IMapper> _mapperMock;
	private readonly Mock<IMediator> _mediatorMock;
	private readonly Mock<ICurrentUserService> _currentUserServiceMock;

	private readonly JobPostController _controller;

	public JobPostControllerTests()
	{
		_mapperMock = new Mock<IMapper>();
		_mediatorMock = new Mock<IMediator>();
		_currentUserServiceMock = new Mock<ICurrentUserService>();

		_controller = new JobPostController(
			_mapperMock.Object,
			_mediatorMock.Object,
			_currentUserServiceMock.Object
		);

		_controller.ControllerContext = new ControllerContext
		{
			HttpContext = new DefaultHttpContext()
		};
	}

	// POST: PostANewJob - SUCCESS
	[Fact]
	public async Task PostANewJob_Post_ValidModel_AppendsTrieu_AndReturnsViewWithSuccessMessage()
	{
		// Arrange
		var model = new JobPostViewModel
		{
			Salary = "10" // không chứa "triệu" hoặc "thỏa thuận"
		};
		_controller.ModelState.Clear();

		// Map location
		_mapperMock.Setup(m => m.Map<CreateLocationDto>(It.IsAny<object>()))
			.Returns(new CreateLocationDto());

		// CreateLocationCommand: controller có await mediator.Send(createLocationCommand)
		// => phải mock đúng kiểu trả về của command.
		_mediatorMock.Setup(m => m.Send(It.IsAny<CreateLocationCommand>(), It.IsAny<CancellationToken>()))
			.Returns(Task.FromResult(new ApiResponse { Success = true })); // nếu type khác -> xem NOTE bên dưới

		// Map job post DTO
		_mapperMock.Setup(m => m.Map<CreateJobPostDto>(It.IsAny<object>()))
			.Returns(new CreateJobPostDto());

		// CreateJobPostCommand returns ApiResponse
		_mediatorMock.Setup(m => m.Send(It.IsAny<CreateJobPostCommand>(), It.IsAny<CancellationToken>()))
			.Returns(Task.FromResult(new ApiResponse { Success = true }));

		// Act
		var result = await _controller.PostANewJob(model);

		// Assert
		Assert.Equal("10 triệu", model.Salary); // kiểm tra logic append "triệu"
		Assert.IsType<ViewResult>(result);
		Assert.Equal("Đăng tin tuyển dụng thành công", _controller.ViewBag.Message);

		// Verify mediator được gọi đúng 2 command chính
		_mediatorMock.Verify(m => m.Send(It.IsAny<CreateLocationCommand>(), It.IsAny<CancellationToken>()), Times.Once);
		_mediatorMock.Verify(m => m.Send(It.IsAny<CreateJobPostCommand>(), It.IsAny<CancellationToken>()), Times.Once);
	}

	// POST: PostANewJob - FAIL (CreateJobPost Success = false => catch)
	[Fact]
	public async Task PostANewJob_Post_CreateJobPostFail_ReturnsViewWithModel_AndErrorMessage()
	{
		// Arrange
		var model = new JobPostViewModel
		{
			Salary = "10"
		};
		_controller.ModelState.Clear();

		_mapperMock.Setup(m => m.Map<CreateLocationDto>(It.IsAny<object>()))
			.Returns(new CreateLocationDto());

		_mediatorMock.Setup(m => m.Send(It.IsAny<CreateLocationCommand>(), It.IsAny<CancellationToken>()))
			.Returns(Task.FromResult(new ApiResponse { Success = true }));

		_mapperMock.Setup(m => m.Map<CreateJobPostDto>(It.IsAny<object>()))
			.Returns(new CreateJobPostDto());

		// CreateJobPost fail => controller throw => catch => return View(model)
		_mediatorMock.Setup(m => m.Send(It.IsAny<CreateJobPostCommand>(), It.IsAny<CancellationToken>()))
			.Returns(Task.FromResult(new ApiResponse { Success = false }));

		// Act
		var result = await _controller.PostANewJob(model);

		// Assert
		var view = Assert.IsType<ViewResult>(result);
		Assert.Same(model, view.Model);
		Assert.Equal("Vui lòng kiểm tra lại thông tin tuyển dụng", _controller.ViewBag.Message);
	}

	// DELETE: DeleteJobPost
	[Fact]
	public async Task DeleteJobPost_ReturnsJson_WithSuccess()
	{
		// Arrange
		_mediatorMock.Setup(m => m.Send(It.IsAny<DeleteJobPostCommand>(), It.IsAny<CancellationToken>()))
			.Returns(Task.FromResult(true));

		// Act
		var result = await _controller.DeleteJobPost(123);

		// Assert
		var json = Assert.IsType<JsonResult>(result);
		Assert.Equal(true, json.Value);

		_mediatorMock.Verify(m => m.Send(It.Is<DeleteJobPostCommand>(c => c.JobPostId == 123), It.IsAny<CancellationToken>()), Times.Once);
	}
}
