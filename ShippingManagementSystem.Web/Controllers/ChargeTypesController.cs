using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShippingManagementSystem.Application.Helper;
using ShippingManagementSystem.Application.UnitOfWork;
using ShippingManagementSystem.Domain.DTOs;
using ShippingManagementSystem.Domain.DTOs.ChargeTypeDTOs;
using ShippingManagementSystem.Domain.Interfaces;
using ShippingManagementSystem.Domain.Specifications.ChargeTypeSpecification;
using ShippingManagementSystem.Web.Swagger.AuthenticationExamples.Responses.Error;
using ShippingManagementSystem.Web.Swagger.ChargeTypesExamples.Requests;
using ShippingManagementSystem.Web.Swagger.ChargeTypesExamples.Responses.Error;
using ShippingManagementSystem.Web.Swagger.ChargeTypesExamples.Responses.Success;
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
    public class ChargeTypesController : ControllerBase
    {
        private readonly IUnitOfWork _unitOfWork;

        public ChargeTypesController(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        }

        #region Get Charge Types

        [HttpGet]
        [Route("~/ChargeTypes/GetAll")]
        [Authorize(Policy =
            $"Permission={ChargeTypes.View};" +
            $"RequiredRole={Roles.Employee};" +
            $"AllowedRole={Roles.Admin},{Roles.Merchant},{Roles.ShippingRepresentative}")]
        [SwaggerOperation(
            OperationId = "GetChargeTypesList",
            Summary = "List charge types",
            Description = "Returns the delivery speed levels (charge types). Each has a name, an `ExtraPrice` and a number of days (`NumOfDay`).\n" +
                          "\n" +
                          "Filters: price range (`ExtraPrice` min and max), duration range (`MinDays` and `MaxDays`) and `IsDeleted`. The maximum `PageSize` is 100.\n" +
                          "\n" +
                          "**Access:** Admin, Merchant, Shipping Representative, or an Employee with the `ChargeTypes.View` permission.\n" +
                          "\n" +
                          "**Errors:**\n" +
                          "- 400: invalid parameters or validation error.\n" +
                          "- 500: unexpected server error.\n" +
                          "\n" +
                          "Errors are plain text.",
            Tags = new[] { "4. Setup & Pricing Data" }
        )]
        [SwaggerRequestExample(typeof(ChargeTypeParams), typeof(ChargeTypeParamsExample))]
        [SwaggerResponseExample(StatusCodes.Status200OK, typeof(GetAllChargeTypesSuccessExample))]
        [SwaggerResponseExample(StatusCodes.Status400BadRequest, typeof(ChargeTypeBadRequestStringExample))]
        [SwaggerResponseExample(StatusCodes.Status500InternalServerError, typeof(InternalErrorExample))]
        [ProducesResponseType(typeof(PaginationResponse<ChargeTypeDTO>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(string), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(string), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetAllChargeTypes([FromQuery] ChargeTypeParams param)
        {
            try
            {
                if (param == null)
                {
                    return BadRequest("Invalid charge type parameters");
                }

                var result = await _unitOfWork.ChargeTypeService.GetAllChargeTypesAsync(param);
                return Ok(result);
            }
            catch (ValidationException ex)
            {
                return BadRequest($"Validation error: {ex.Message}");
            }
            catch (Exception ex)
            {
                // Log exception here (e.g., using ILogger)
                return StatusCode(500, "An unexpected error occurred while retrieving charge types");
            }
        }

        #endregion

        #region Get Charge Type By Id

        [HttpGet]
        [Route("~/ChargeTypes/GetById/{id:int}")]
        [Authorize(Policy =
        $"Permission={ChargeTypes.View};" +
        $"RequiredRole={Roles.Employee};" +
        $"AllowedRole={Roles.Admin},{Roles.Merchant},{Roles.ShippingRepresentative}")]
        [SwaggerOperation(
            OperationId = "GetChargeTypeDetails",
            Summary = "Get a charge type by id",
            Description = "Returns one charge type: name, `ExtraPrice` and `NumOfDay`.\n" +
                          "\n" +
                          "**Access:** Admin, Merchant, Shipping Representative, or an Employee with the `ChargeTypes.View` permission.\n" +
                          "\n" +
                          "**Errors:**\n" +
                          "- 400: id is zero or negative.\n" +
                          "- 404: charge type not found.\n" +
                          "- 500: unexpected server error.\n" +
                          "\n" +
                          "Errors are plain text.",
            Tags = new[] { "4. Setup & Pricing Data" }
        )]
        [SwaggerResponseExample(StatusCodes.Status200OK, typeof(GetChargeTypeByIdSuccessExample))]
        [SwaggerResponseExample(StatusCodes.Status404NotFound, typeof(ChargeTypeNotFoundStringExample))]
        [SwaggerResponseExample(StatusCodes.Status500InternalServerError, typeof(ChargeTypeInternalErrorStringExample))]
        [ProducesResponseType(typeof(ChargeTypeDTO), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(string), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(string), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(string), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetChargeTypeById(int id)
        {
            try
            {
                if (id <= 0)
                {
                    return BadRequest("Invalid charge type ID");
                }

                var chargeType = await _unitOfWork.ChargeTypeService.GetChargeTypeByIdAsync(id);
                if (chargeType == null)
                {
                    return NotFound($"Charge type with ID {id} not found");
                }

                return Ok(chargeType);
            }
            catch (Exception ex)
            {
                // Log exception here
                return StatusCode(500, $"An error occurred while retrieving charge type with ID {id}");
            }
        }
        #endregion

        #region Create Charge Type

        [HttpPost]
        [Route("~/ChargeTypes/Create")]
        [Authorize(Policy =
        $"Permission={ChargeTypes.Create};" +
        $"RequiredRole={Roles.Employee};" +
        $"AllowedRole={Roles.Admin}")]
        [SwaggerOperation(
            OperationId = "PostCreateChargeType",
            Summary = "Create a charge type",
            Description = "Creates a delivery speed level. The name must be unique (the check ignores case). `ExtraPrice` and `NumOfDay` must be greater than zero. The new charge type is active. Its `ExtraPrice` is added to the fee of every order that uses it.\n" +
                          "\n" +
                          "On success the response is a text message.\n" +
                          "\n" +
                          "**Access:** Admin, or an Employee with the `ChargeTypes.Create` permission.\n" +
                          "\n" +
                          "**Errors:**\n" +
                          "- 400: missing name, a value of zero or less, or the name already exists.\n" +
                          "- 500: unexpected server error.\n" +
                          "\n" +
                          "Errors are plain text.",
            Tags = new[] { "4. Setup & Pricing Data" }
        )]
        [SwaggerRequestExample(typeof(CreateChargeTypeDTO), typeof(CreateChargeTypeRequestExample))]
        [SwaggerResponseExample(StatusCodes.Status200OK, typeof(ChargeTypeCreateSuccessExample))]
        [SwaggerResponseExample(StatusCodes.Status400BadRequest, typeof(ChargeTypeCreateErrorExample))]
        [SwaggerResponseExample(StatusCodes.Status500InternalServerError, typeof(ChargeTypeInternalErrorStringExample))]
        [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(string), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(string), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> CreateChargeType([FromBody] CreateChargeTypeDTO chargeTypeDTO)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(ModelState);
                }

                if (chargeTypeDTO == null)
                {
                    return BadRequest("Charge type data is required");
                }

                var result = await _unitOfWork.ChargeTypeService.CreateChargeTypeAsync(chargeTypeDTO);

                if (!result.IsSuccess)
                {
                    return BadRequest(result.Message);
                }

                return Ok(result.Message);
            }
            catch (ValidationException ex)
            {
                return BadRequest($"Validation error: {ex.Message}");
            }
            catch (Exception ex)
            {
                // Log exception here
                return StatusCode(500, "An error occurred while creating the charge type");
            }
        }

        #endregion

        #region Update Charge Type

        [HttpPut]
        [Route("~/ChargeTypes/Update/{id:int}")]
        [Authorize(Policy =
        $"Permission={ChargeTypes.Edit};" +
        $"RequiredRole={Roles.Employee};" +
        $"AllowedRole={Roles.Admin}")]
        [SwaggerOperation(
            OperationId = "PutUpdateChargeType",
            Summary = "Update a charge type",
            Description = "Partial update. `Name` changes only if you send a non-empty value. For `ExtraPrice` and `NumOfDay`, a value of 0 or less (or `null`) keeps the current value.\n" +
                          "\n" +
                          "A new price applies to orders created afterwards. Existing orders keep their price.\n" +
                          "\n" +
                          "**Access:** Admin, or an Employee with the `ChargeTypes.Edit` permission.\n" +
                          "\n" +
                          "**Errors:**\n" +
                          "- 400: invalid id, charge type not found, or validation error.\n" +
                          "- 500: unexpected server error.\n" +
                          "\n" +
                          "Errors are plain text.",
            Tags = new[] { "4. Setup & Pricing Data" }
        )]
        [SwaggerRequestExample(typeof(ChargeTypeDTO), typeof(UpdateChargeTypeRequestExample))]
        [SwaggerResponseExample(StatusCodes.Status200OK, typeof(ChargeTypeUpdateSuccessExample))]
        [SwaggerResponseExample(StatusCodes.Status400BadRequest, typeof(ChargeTypeUpdateNotFoundExample))]
        [SwaggerResponseExample(StatusCodes.Status500InternalServerError, typeof(ChargeTypeInternalErrorStringExample))]
        [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(string), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(string), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> UpdateChargeType(int id, [FromBody] ChargeTypeDTO chargeTypeDTO)
        {
            try
            {
                if (id <= 0)
                {
                    return BadRequest("Invalid charge type ID");
                }

                if (!ModelState.IsValid)
                {
                    return BadRequest(ModelState);
                }

                if (chargeTypeDTO == null)
                {
                    return BadRequest("Charge type data is required");
                }

                var result = await _unitOfWork.ChargeTypeService.UpdateChargeTypeAsync(id, chargeTypeDTO);

                if (!result.IsSuccess)
                {
                    return BadRequest(result.Message);
                }

                return Ok(result.Message);
            }
            catch (ValidationException ex)
            {
                return BadRequest($"Validation error: {ex.Message}");
            }
            catch (Exception ex)
            {
                // Log exception here
                return StatusCode(500, $"An error occurred while updating charge type with ID {id}");
            }
        }

        #endregion

        #region Delete Charge Type
        [HttpDelete]
        [Route("~/ChargeTypes/Delete/{id:int}")]
        [Authorize(Policy =
        $"Permission={ChargeTypes.Delete};" +
        $"RequiredRole={Roles.Employee};" +
        $"AllowedRole={Roles.Admin}")]
        [SwaggerOperation(
            OperationId = "DeleteChargeTypeStatus",
            Summary = "Delete or restore a charge type",
            Description = "Soft delete. The `IsDeleted` flag is flipped, so calling it again restores the charge type. Use it to take a delivery level out of use without losing the orders that reference it.\n" +
                          "\n" +
                          "**Access:** Admin, or an Employee with the `ChargeTypes.Delete` permission.\n" +
                          "\n" +
                          "**Errors:**\n" +
                          "- 400: id is zero or negative.\n" +
                          "- 404: charge type not found.\n" +
                          "- 500: unexpected server error.\n" +
                          "\n" +
                          "Errors are plain text.",
            Tags = new[] { "4. Setup & Pricing Data" }
        )]
        [SwaggerResponseExample(StatusCodes.Status200OK, typeof(ChargeTypeDeleteSuccessExample))]
        [SwaggerResponseExample(StatusCodes.Status404NotFound, typeof(ChargeTypeDeleteNotFoundExample))]
        [SwaggerResponseExample(StatusCodes.Status400BadRequest, typeof(ChargeTypeDeleteBadRequestExample))]
        [SwaggerResponseExample(StatusCodes.Status500InternalServerError, typeof(ChargeTypeInternalErrorStringExample))]
        [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(string), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(string), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(string), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> DeleteChargeType(int id)
        {
            try
            {
                if (id <= 0)
                {
                    return BadRequest("Invalid charge type ID");
                }

                var result = await _unitOfWork.ChargeTypeService.DeleteChargeTypeAsync(id);

                if (!result.IsSuccess)
                {
                    return NotFound(result.Message);
                }

                return Ok(result.Message);
            }
            catch (Exception ex)
            {
                // Log exception here
                return StatusCode(500, $"An error occurred while deleting charge type with ID {id}");
            }
        }

        #endregion

    }
}
