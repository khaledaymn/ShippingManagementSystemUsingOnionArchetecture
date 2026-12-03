using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShippingManagementSystem.Application.Helper;
using ShippingManagementSystem.Application.Services;
using ShippingManagementSystem.Application.UnitOfWork;
using ShippingManagementSystem.Domain.DTOs;
using ShippingManagementSystem.Domain.DTOs.CityDTOs;
using ShippingManagementSystem.Domain.Interfaces;
using ShippingManagementSystem.Domain.Specifications.CitySpecification;
using ShippingManagementSystem.Web.Swagger.AuthenticationExamples.Responses.Error;
using ShippingManagementSystem.Web.Swagger.CitiesExamples_.Requests;
using ShippingManagementSystem.Web.Swagger.CitiesExamples_.Responses.Error;
using ShippingManagementSystem.Web.Swagger.CitiesExamples_.Responses.Success;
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
    public class CitiesController : ControllerBase
    {
        private readonly IUnitOfWork _unitOfWork;

        public CitiesController(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        }

        #region Get All Cities
        [HttpGet]
        [Route("~/Cities/GetAll")]
        [Authorize(Policy =
            $"Permission={Cities.View};" +
            $"RequiredRole={Roles.Employee};" +
            $"AllowedRole={Roles.Admin},{Roles.Merchant},{Roles.ShippingRepresentative}")]
        [SwaggerOperation(
            OperationId = "GetCitiesList",
            Summary = "List cities",
            Description = "Returns a paginated list of cities with their `ChargePrice`, `PickUpPrice` and governorate name.\n" +
                          "\n" +
                          "Filters: `Search`, `GovernorateId`, charge price range (`MinChargePrice`, `MaxChargePrice`), pickup price range (`MinPickUpPrice`, `MaxPickUpPrice`) and `IsDeleted`. `PageIndex` and `PageSize` must be at least 1. The maximum `PageSize` is 20.\n" +
                          "\n" +
                          "**Access:** Admin, Merchant, Shipping Representative, or an Employee with the `Cities.View` permission.\n" +
                          "\n" +
                          "**Errors:**\n" +
                          "- 400: invalid paging values.\n" +
                          "- 500: unexpected server error.",
            Tags = new[] { "4. Setup & Pricing Data" }
        )]
        [SwaggerRequestExample(typeof(CityParams), typeof(CityParamsExample))]
        [SwaggerResponseExample(StatusCodes.Status200OK, typeof(GetAllCitiesSuccessExample))]
        [SwaggerResponseExample(StatusCodes.Status400BadRequest, typeof(CityPaginationErrorExample))]
        [SwaggerResponseExample(StatusCodes.Status400BadRequest, typeof(CityParamBadRequestExample))]
        [SwaggerResponseExample(StatusCodes.Status500InternalServerError, typeof(InternalErrorExample))]
        [ProducesResponseType(typeof(PaginationResponse<CityDTO>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetAllCities([FromQuery] CityParams param)
        {
            try
            {
                if (param == null)
                {
                    return BadRequest(new { message = "Invalid city parameters" });
                }

                // Validate pagination parameters
                if (param.PageIndex < 1 || param.PageSize < 1)
                {
                    return BadRequest(new { message = "PageIndex and PageSize must be greater than 0" });
                }

                var result = await _unitOfWork.CityService.GetAllCitiesAsync(param);
                return Ok(result);
            }
            catch (Exception ex)
            {
                // Log the exception (using a logging framework in production)
                return StatusCode(500, new { message = "An error occurred while retrieving cities", error = ex.Message });
            }
        }
        #endregion

        #region Get City By Id
        [HttpGet]
        [Route("~/Cities/GetCityById/{id}")]
        [Authorize(Policy =
            $"Permission={Cities.View};" +
            $"RequiredRole={Roles.Employee};" +
            $"AllowedRole={Roles.Admin},{Roles.Merchant},{Roles.ShippingRepresentative}")]
        [SwaggerOperation(
            OperationId = "GetCityDetails",
            Summary = "Get a city by id",
            Description = "Returns one city with its prices and governorate name. A deleted city is still returned when you ask for it by id.\n" +
                          "\n" +
                          "**Access:** Admin, Merchant, Shipping Representative, or an Employee with the `Cities.View` permission.\n" +
                          "\n" +
                          "**Errors:**\n" +
                          "- 400: id is zero or negative.\n" +
                          "- 404: city not found.\n" +
                          "- 500: unexpected server error.",
            Tags = new[] { "4. Setup & Pricing Data" }
        )]
        [SwaggerResponseExample(StatusCodes.Status200OK, typeof(GetCityByIdSuccessExample))]
        [SwaggerResponseExample(StatusCodes.Status404NotFound, typeof(CityNotFoundExample))]
        [SwaggerResponseExample(StatusCodes.Status500InternalServerError, typeof(InternalErrorExample))]
        [ProducesResponseType(typeof(CityDTO), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetCityById(int id)
        {
            try
            {
                if (id <= 0)
                {
                    return BadRequest(new { message = "Invalid city ID" });
                }

                var city = await _unitOfWork.CityService.GetCityByIdAsync(id);
                if (city == null)
                {
                    return NotFound(new { message = $"City with ID {id} not found" });
                }

                return Ok(city);
            }
            catch (Exception ex)
            {
                // Log the exception
                return StatusCode(500, new { message = $"An error occurred while retrieving city with ID {id}", error = ex.Message });
            }
        }
        #endregion

        #region Create City
        [HttpPost]
        [Route("~/Cities/CreateCity")]
        [Authorize(Policy =
            $"Permission={Cities.Create};" +
            $"RequiredRole={Roles.Employee};" +
            $"AllowedRole={Roles.Admin}")]
        [SwaggerOperation(
            OperationId = "PostCreateCity",
            Summary = "Create a city",
            Description = "Creates a city in an existing governorate. `ChargePrice` and `PickUpPrice` cannot be negative. The name is required, must be unique and can be at most 100 characters. The new city is active.\n" +
                          "\n" +
                          "**Access:** Admin, or an Employee with the `Cities.Create` permission.\n" +
                          "\n" +
                          "**Errors:**\n" +
                          "- 400: negative price, unknown governorate or invalid name.\n" +
                          "- 201: city created.\n" +
                          "- 500: unexpected server error.",
            Tags = new[] { "4. Setup & Pricing Data" }
        )]
        [SwaggerRequestExample(typeof(CreateCityDTO), typeof(CreateCityRequestExample))]
        [SwaggerResponseExample(StatusCodes.Status201Created, typeof(CreateCitySuccessExample))]
        [SwaggerResponseExample(StatusCodes.Status400BadRequest, typeof(CityGovernorateNotFoundExample))]
        [SwaggerResponseExample(StatusCodes.Status500InternalServerError, typeof(InternalErrorExample))]
        [ProducesResponseType(typeof(SuccessResponse), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> CreateCity([FromBody] CreateCityDTO cityDTO)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(new
                    {
                        message = "Invalid city data",
                        errors = ModelState.Values.SelectMany(v => v.Errors)
                            .Select(e => e.ErrorMessage)
                    });
                }

                // Additional validation
                if (string.IsNullOrWhiteSpace(cityDTO.Name))
                {
                    return BadRequest(new { message = "City name is required" });
                }

                if (cityDTO.ChargePrice < 0 || cityDTO.PickUpPrice < 0)
                {
                    return BadRequest(new { message = "Prices cannot be negative" });
                }

                if (cityDTO.GovernorateId <= 0)
                {
                    return BadRequest(new { message = "Invalid Governorate ID" });
                }

                var (isSuccess, message) = await _unitOfWork.CityService.CreateCityAsync(cityDTO);

                if (!isSuccess)
                {
                    return BadRequest(new { message });
                }

                return Created("",  message );
            }
            catch (Exception ex)
            {
                // Log the exception
                return StatusCode(500, new { message = "An error occurred while creating the city", error = ex.Message });
            }
        }
        #endregion

        #region Edit City
        [HttpPut]
        [Route("~/Cities/Edit")]
        [Authorize(Policy =
             $"Permission={Cities.Edit};" +
             $"RequiredRole={Roles.Employee};" +
             $"AllowedRole={Roles.Admin}")]
        [SwaggerOperation(
            OperationId = "PutUpdateCity",
            Summary = "Update a city",
            Description = "Partial update. `Name` changes only if you send a non-empty value. `ChargePrice` and `PickUpPrice` change only if you send them, and cannot be negative. If you change `GovernorateId`, the new governorate must exist.\n" +
                          "\n" +
                          "**Access:** Admin, or an Employee with the `Cities.Edit` permission.\n" +
                          "\n" +
                          "**Errors:**\n" +
                          "- 400: negative price, empty name or unknown governorate.\n" +
                          "- 404: city not found.\n" +
                          "- 500: unexpected server error.",
            Tags = new[] { "4. Setup & Pricing Data" }
        )]
        [SwaggerRequestExample(typeof(EditCityDTO), typeof(EditCityRequestExample))]
        [SwaggerResponseExample(StatusCodes.Status200OK, typeof(EditCitySuccessExample))]
        [SwaggerResponseExample(StatusCodes.Status400BadRequest, typeof(CityNegativePriceErrorExample))]
        [SwaggerResponseExample(StatusCodes.Status404NotFound, typeof(CityNotFoundByIdExample))]
        [SwaggerResponseExample(StatusCodes.Status500InternalServerError, typeof(InternalErrorExample))]
        [ProducesResponseType(typeof(SuccessResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> EditCity([FromBody] EditCityDTO cityDTO)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(new
                    {
                        message = "Invalid city data",
                        errors = ModelState.Values.SelectMany(v => v.Errors)
                            .Select(e => e.ErrorMessage)
                    });
                }

                if (cityDTO.Id <= 0)
                {
                    return BadRequest(new { message = "Invalid city ID" });
                }

                // Additional validation
                if (!string.IsNullOrEmpty(cityDTO.Name) && string.IsNullOrWhiteSpace(cityDTO.Name))
                {
                    return BadRequest(new { message = "City name cannot be empty or whitespace" });
                }

                if (cityDTO.ChargePrice.HasValue && cityDTO.ChargePrice < 0)
                {
                    return BadRequest(new { message = "Charge price cannot be negative" });
                }

                if (cityDTO.PickUpPrice.HasValue && cityDTO.PickUpPrice < 0)
                {
                    return BadRequest(new { message = "Pick-up price cannot be negative" });
                }

                if (cityDTO.GovernorateId.HasValue && cityDTO.GovernorateId <= 0)
                {
                    return BadRequest(new { message = "Invalid Governorate ID" });
                }

                var (isSuccess, message) = await _unitOfWork.CityService.EditCityAsync(cityDTO);

                if (!isSuccess)
                {
                    return NotFound(new { message });
                }

                return Ok(new { message });
            }
            catch (Exception ex)
            {
                // Log the exception
                return StatusCode(500, new { message = "An error occurred while updating the city", error = ex.Message });
            }
        }
        #endregion

        #region Delete City

        [HttpDelete]
        [Route("~/Cities/DeleteCity/{id}")]
        [Authorize(Policy =
            $"Permission={Cities.Delete};" +
            $"RequiredRole={Roles.Employee};" +
            $"AllowedRole={Roles.Admin}")]
        [SwaggerOperation(
            OperationId = "DeleteCityStatus",
            Summary = "Delete or restore a city",
            Description = "Soft delete. The `IsDeleted` flag is flipped, so calling it again restores the city. Old orders and branches that use the city are not affected.\n" +
                          "\n" +
                          "**Access:** Admin, or an Employee with the `Cities.Delete` permission.\n" +
                          "\n" +
                          "**Errors:**\n" +
                          "- 400: id is zero or negative.\n" +
                          "- 404: city not found.\n" +
                          "- 500: unexpected server error.\n" +
                          "\n" +
                          "Error bodies are JSON with a `message` field.",
            Tags = new[] { "4. Setup & Pricing Data" }
        )]
        [SwaggerResponseExample(StatusCodes.Status200OK, typeof(DeleteCitySuccessExample))]
        [SwaggerResponseExample(StatusCodes.Status404NotFound, typeof(DeleteCityNotFoundExample))]
        [SwaggerResponseExample(StatusCodes.Status500InternalServerError, typeof(InternalErrorExample))]
        [ProducesResponseType(typeof(SuccessResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> DeleteCity(int id)
        {
            try
            {
                if (id <= 0)
                {
                    return BadRequest(new { message = "Invalid city ID" });
                }

                var (isSuccess, message) = await _unitOfWork.CityService.DeleteCityAsync(id);

                if (!isSuccess)
                {
                    return NotFound(new { message });
                }

                return Ok(new { message });
            }
            catch (Exception ex)
            {
                // Log the exception
                return StatusCode(500, new { message = "An error occurred while deleting the city", error = ex.Message });
            }
        }
        #endregion
    }
}
