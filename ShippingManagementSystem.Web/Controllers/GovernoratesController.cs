using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShippingManagementSystem.Application.Helper;
using ShippingManagementSystem.Application.UnitOfWork;
using ShippingManagementSystem.Domain.DTOs;
using ShippingManagementSystem.Domain.DTOs.GovernorateDTOs;
using ShippingManagementSystem.Domain.Interfaces;
using ShippingManagementSystem.Domain.Specifications.GovernorateSpecification;
using ShippingManagementSystem.Web.Swagger.AuthenticationExamples.Responses.Error;
using ShippingManagementSystem.Web.Swagger.GovernoratesExamples.Requests;
using ShippingManagementSystem.Web.Swagger.GovernoratesExamples.Responses.Error;
using ShippingManagementSystem.Web.Swagger.GovernoratesExamples.Responses.Success;
using ShippingManagementSystem.Web.Swagger.Schemas;
using Swashbuckle.AspNetCore.Annotations;
using Swashbuckle.AspNetCore.Filters;
using System;
using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;

namespace ShippingManagementSystem.Web.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class GovernoratesController : ControllerBase
    {
        private readonly IUnitOfWork _unitOfWork;

        public GovernoratesController(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        }

        #region Get All Governorates
        [HttpGet]
        [Route("~/Governorates/GetAll")]
        [Authorize(Policy =
            $"Permission={Governorates.View};" +
            $"RequiredRole={Roles.Employee};" +
            $"AllowedRole={Roles.Admin},{Roles.Merchant},{Roles.ShippingRepresentative}")]
        [SwaggerOperation(
            OperationId = "GetGovernoratesList",
            Summary = "List governorates",
            Description = "Returns a paginated list of governorates. You can search by name, show deleted ones with `IsDeleted` and sort. `PageIndex` and `PageSize` must be at least 1. The maximum `PageSize` is 100.\n" +
                          "\n" +
                          "**Access:** Admin, Merchant, Shipping Representative, or an Employee with the `Governorates.View` permission.\n" +
                          "\n" +
                          "**Errors:**\n" +
                          "- 400: invalid paging or sort values.\n" +
                          "- 500: unexpected server error.",
            Tags = new[] { "4. Setup & Pricing Data" }
        )]
        [SwaggerRequestExample(typeof(GovernorateParams), typeof(GovernorateParamsExample))]
        [SwaggerResponseExample(StatusCodes.Status200OK, typeof(GetAllGovernoratesSuccessExample))]
        [SwaggerResponseExample(StatusCodes.Status400BadRequest, typeof(BadRequestExample))]
        [SwaggerResponseExample(StatusCodes.Status500InternalServerError, typeof(InternalErrorExample))]
        [ProducesResponseType(typeof(PaginationResponse<GovernorateDTO>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetAllGovernorates([FromQuery] GovernorateParams param)
        {
            try
            {
                if (param == null)
                {
                    return BadRequest(new ErrorResponse
                    {
                        StatusCode = 400,
                        Message = "Invalid governorate parameters"
                    });
                }

                // Validate pagination parameters
                if (param.PageIndex < 1 || param.PageSize < 1)
                {
                    return BadRequest(new ErrorResponse
                    {
                        StatusCode = 400,
                        Message = "PageIndex and PageSize must be greater than 0"
                    });
                }

                var result = await _unitOfWork.GovernorateService.GetAllGovernoratesAsync(param);
                return Ok(result);
            }
            catch (Exception ex)
            {
                // Log the exception (using a logging framework in production)
                return StatusCode(500, new { message = "An error occurred while retrieving governorates", error = ex.Message });
            }
        }
        #endregion

        #region Get Governorate By ID
        [HttpGet]
        [Route("~/Governorates/GetById/{id:int}")]
        [Authorize(Policy =
            $"Permission={Governorates.View};" +
            $"RequiredRole={Roles.Employee};" +
            $"AllowedRole={Roles.Admin},{Roles.Merchant},{Roles.ShippingRepresentative}")]
        [SwaggerOperation(
            OperationId = "GetGovernorateDetails",
            Summary = "Get a governorate by id",
            Description = "Returns one governorate.\n" +
                          "\n" +
                          "**Access:** Admin, Merchant, Shipping Representative, or an Employee with the `Governorates.View` permission.\n" +
                          "\n" +
                          "**Errors:**\n" +
                          "- 400: id is zero or negative.\n" +
                          "- 404: governorate not found.\n" +
                          "- 500: unexpected server error.",
            Tags = new[] { "4. Setup & Pricing Data" }
        )]
        [SwaggerResponseExample(StatusCodes.Status200OK, typeof(GetGovernorateByIdSuccessExample))]
        [SwaggerResponseExample(StatusCodes.Status404NotFound, typeof(GovernorateNotFoundExample))]
        [SwaggerResponseExample(StatusCodes.Status500InternalServerError, typeof(InternalErrorExample))]
        [ProducesResponseType(typeof(GovernorateDTO), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetGovernorateById(int id)
        {
            try
            {
                if (id <= 0)
                {
                    return BadRequest(new { message = "Invalid governorate ID" });
                }

                var governorate = await _unitOfWork.GovernorateService.GetGovernorateByIdAsync(id);
                if (governorate == null)
                {
                    return NotFound(new { message = $"Governorate with ID {id} not found" });
                }

                return Ok(governorate);
            }
            catch (Exception ex)
            {
                // Log the exception
                return StatusCode(500, new { message = $"An error occurred while retrieving governorate with ID {id}", error = ex.Message });
            }
        }

        #endregion

        #region Create Governorate
        [HttpPost]
        [Route("~/Governorates/Create")]
        [Authorize(Policy =
            $"Permission={Governorates.Create};" +
            $"RequiredRole={Roles.Employee};" +
            $"AllowedRole={Roles.Admin}")]
        [SwaggerOperation(
            OperationId = "PostCreateGovernorate",
            Summary = "Create a governorate",
            Description = "Creates a governorate. `Name` is required and can be at most 100 characters. The new governorate is active.\n" +
                          "\n" +
                          "**Access:** Admin, or an Employee with the `Governorates.Create` permission.\n" +
                          "\n" +
                          "**Errors:**\n" +
                          "- 400: invalid name.\n" +
                          "- 201: governorate created.\n" +
                          "- 500: unexpected server error.",
            Tags = new[] { "4. Setup & Pricing Data" }
        )]
        [SwaggerRequestExample(typeof(CreateGovernorateDTO), typeof(CreateGovernorateRequestExample))]
        [SwaggerResponseExample(StatusCodes.Status201Created, typeof(CreateGovernorateSuccessExample))]
        [SwaggerResponseExample(StatusCodes.Status400BadRequest, typeof(CreateGovernorateValidationErrorExample))]
        [SwaggerResponseExample(StatusCodes.Status500InternalServerError, typeof(InternalErrorExample))]
        [ProducesResponseType(typeof(SuccessResponse), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> CreateGovernorate([FromBody] CreateGovernorateDTO governorateDTO)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(new
                    {
                        message = "Invalid governorate data",
                        errors = ModelState.Values.SelectMany(v => v.Errors)
                            .Select(e => e.ErrorMessage)
                    });
                }

                // Additional validation
                if (string.IsNullOrWhiteSpace(governorateDTO.Name))
                {
                    return BadRequest(new { message = "Governorate name is required" });
                }

                var (isSuccess, message) = await _unitOfWork.GovernorateService.CreateGovernorateAsync(governorateDTO);

                if (!isSuccess)
                {
                    return BadRequest(new { message });
                }

                return Created("", governorateDTO);
            }
            catch (Exception ex)
            {
                // Log the exception
                return StatusCode(500, new { message = "An error occurred while creating the governorate", error = ex.Message });
            }
        }
        #endregion

        #region Update Governorate
        [HttpPut]
        [Route("~/Governorates/Update/{id:int}")]
        [Authorize(Policy =
            $"Permission={Governorates.Edit};" +
            $"RequiredRole={Roles.Employee};" +
            $"AllowedRole={Roles.Admin}")]
        [SwaggerOperation(
            OperationId = "PutUpdateGovernorate",
            Summary = "Update a governorate",
            Description = "Changes the name of a governorate. The `{id}` in the URL must match the `Id` in the body. The name is only changed if you send a non-empty value.\n" +
                          "\n" +
                          "**Access:** Admin, or an Employee with the `Governorates.Edit` permission.\n" +
                          "\n" +
                          "**Errors:**\n" +
                          "- 400: ids do not match or the name is empty.\n" +
                          "- 404: governorate not found.\n" +
                          "- 500: unexpected server error.",
            Tags = new[] { "4. Setup & Pricing Data" }
        )]
        [SwaggerRequestExample(typeof(GovernorateDTO), typeof(UpdateGovernorateRequestExample))]
        [SwaggerResponseExample(StatusCodes.Status200OK, typeof(GovernorateUpdateSuccessExample))]
        [SwaggerResponseExample(StatusCodes.Status400BadRequest, typeof(GovernorateIdMismatchExample))]
        [SwaggerResponseExample(StatusCodes.Status404NotFound, typeof(GovernorateNotFoundExample))]
        [ProducesResponseType(typeof(SuccessResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> UpdateGovernorate(int id, [FromBody] GovernorateDTO governorateDTO)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(new
                    {
                        message = "Invalid governorate data",
                        errors = ModelState.Values.SelectMany(v => v.Errors)
                            .Select(e => e.ErrorMessage)
                    });
                }

                if (id <= 0)
                {
                    return BadRequest(new { message = "Invalid governorate ID" });
                }

                if (id != governorateDTO.Id)
                {
                    return BadRequest(new { message = "Governorate ID in URL does not match the DTO ID" });
                }

                // Additional validation
                if (string.IsNullOrWhiteSpace(governorateDTO.Name))
                {
                    return BadRequest(new { message = "Governorate name cannot be empty or whitespace" });
                }

                var (isSuccess, message) = await _unitOfWork.GovernorateService.UpdateGovernorateAsync(id, governorateDTO);

                if (!isSuccess)
                {
                    return NotFound(new { message });
                }

                return Ok(new { message });
            }
            catch (Exception ex)
            {
                // Log the exception
                return StatusCode(500, new { message = "An error occurred while updating the governorate", error = ex.Message });
            }
        }
        #endregion

        #region Delete Governorate
        [HttpDelete]
        [Route("~/Governorates/Delete/{id:int}")]
        [Authorize(Policy =
            $"Permission={Governorates.Delete};" +
            $"RequiredRole={Roles.Employee};" +
            $"AllowedRole={Roles.Admin}")]
        [SwaggerOperation(
            OperationId = "DeleteGovernorateStatus",
            Summary = "Delete or restore a governorate",
            Description = "Soft delete. The `IsDeleted` flag is flipped, so calling it again restores the governorate. Cities, branches and orders that use it are not affected. The response is a message with the governorate name.\n" +
                          "\n" +
                          "**Access:** Admin, or an Employee with the `Governorates.Delete` permission.\n" +
                          "\n" +
                          "**Errors:**\n" +
                          "- 400: id is zero or negative.\n" +
                          "- 404: governorate not found.\n" +
                          "- 500: unexpected server error.",
            Tags = new[] { "4. Setup & Pricing Data" }
        )]
        [SwaggerResponseExample(StatusCodes.Status200OK, typeof(DeleteGovernorateSuccessExample))]
        [SwaggerResponseExample(StatusCodes.Status404NotFound, typeof(DeleteGovernorateNotFoundExample))]
        [SwaggerResponseExample(StatusCodes.Status500InternalServerError, typeof(InternalErrorExample))]
        [ProducesResponseType(typeof(SuccessResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> DeleteGovernorate(int id)
        {
            try
            {
                if (id <= 0)
                {
                    return BadRequest(new { message = "Invalid governorate ID" });
                }

                var (isSuccess, message) = await _unitOfWork.GovernorateService.DeleteGovernorateAsync(id);

                if (!isSuccess)
                {
                    return NotFound(new { message });
                }

                return Ok(new { message });
            }
            catch (Exception ex)
            {
                // Log the exception
                return StatusCode(500, new { message = "An error occurred while deleting the governorate", error = ex.Message });
            }
        }

        #endregion
    }
}
