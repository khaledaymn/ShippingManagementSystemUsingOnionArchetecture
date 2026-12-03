using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShippingManagementSystem.Application.Exptions;
using ShippingManagementSystem.Application.Helper;
using ShippingManagementSystem.Application.UnitOfWork;
using ShippingManagementSystem.Domain.DTOs;
using ShippingManagementSystem.Domain.DTOs.ShippingRepresentativeDTOs;
using ShippingManagementSystem.Domain.Interfaces;
using ShippingManagementSystem.Domain.Specifications.CustomSpecification.ShippingRepresentativeSpecification;
using ShippingManagementSystem.Web.Swagger.AuthenticationExamples.Responses.Error;
using ShippingManagementSystem.Web.Swagger.Schemas;
using ShippingManagementSystem.Web.Swagger.ShippingRepresentativesExamples.Requests;
using ShippingManagementSystem.Web.Swagger.ShippingRepresentativesExamples.Responses.Error;
using ShippingManagementSystem.Web.Swagger.ShippingRepresentativesExamples.Responses.Success;
using Swashbuckle.AspNetCore.Annotations;
using Swashbuckle.AspNetCore.Filters;
using System.Threading.Tasks;

namespace ShippingManagementSystem.Web.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)] 
    public class ShippingRepresentativesController : ControllerBase
    {
        private readonly IUnitOfWork _unitOfWork;

        public ShippingRepresentativesController(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        }

        #region Get All Shipping Representatives

        [HttpGet]
        [Route("~/ShippingRepresentatives/GetAll")]
        [Authorize(Policy =
            $"Permission={ShippingRepresentatives.View};" +
            $"RequiredRole={Roles.Employee};" +
            $"AllowedRole={Roles.Admin}")]
        [SwaggerOperation(
            OperationId = "GetShippingRepsList",
            Summary = "List shipping representatives",
            Description = "Returns a paginated list of representatives. Each has account details, the commission settings (`DiscountType` and `CompanyPercentage`) and the names of the governorates they cover.\n" +
                          "\n" +
                          "The maximum `PageSize` is 10.\n" +
                          "\n" +
                          "**Access:** Admin, or an Employee with the `ShippingRepresentatives.View` permission.",
            Tags = new[] { "3. Merchants & Representatives" }
        )]
        [SwaggerRequestExample(typeof(ShippingRepresentativeParams), typeof(ShippingRepParamsExample))]
        [SwaggerResponseExample(StatusCodes.Status200OK, typeof(GetAllShippingRepsSuccessExample))]
        [SwaggerResponseExample(StatusCodes.Status400BadRequest, typeof(GetShippingRepsBadRequestExample))]
        [SwaggerResponseExample(StatusCodes.Status500InternalServerError, typeof(InternalErrorExample))]
        [ProducesResponseType(typeof(PaginationResponse<ShippingRepresentativeDTO>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<PaginationResponse<ShippingRepresentativeDTO>>> GetAll([FromQuery] ShippingRepresentativeParams param)
        {
            try
            {
                var result = await _unitOfWork.ShippingRepresentativeServices.GetAllShippingRepresentativesAsync(param);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(new { Message = $"An error occurred: {ex.Message}" });
            }
        }

        #endregion

        #region Get Shipping Representative By Id

        [HttpGet]
        [Route("~/ShippingRepresentatives/GetById/{id}")]
        [Authorize(Policy =
            $"Permission={ShippingRepresentatives.View};" +
            $"RequiredRole={Roles.Employee};" +
            $"AllowedRole={Roles.Admin}")]
        [SwaggerOperation(
            OperationId = "GetShippingRepProfile",
            Summary = "Get a shipping representative by id",
            Description = "Returns one representative with account details, commission settings and covered governorates.\n" +
                          "\n" +
                          "**Access:** Admin, or an Employee with the `ShippingRepresentatives.View` permission.\n" +
                          "\n" +
                          "**Errors:**\n" +
                          "- 404: representative not found.",
            Tags = new[] { "3. Merchants & Representatives" }
        )]
        [SwaggerResponseExample(StatusCodes.Status200OK, typeof(GetShippingRepByIdSuccessExample))]
        [SwaggerResponseExample(StatusCodes.Status404NotFound, typeof(ShippingRepNotFoundExample))]
        [SwaggerResponseExample(StatusCodes.Status500InternalServerError, typeof(InternalServerErrorExample))]
        [ProducesResponseType(typeof(ShippingRepresentativeDTO), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<ShippingRepresentativeDTO>> GetById(string id)
        {
            try
            {
                var shippingRepresentative = await _unitOfWork.ShippingRepresentativeServices.GetShippingRepresentativeByIdAsync(id);
                if (shippingRepresentative == null)
                    return NotFound(new { Message = "Shipping representative not found." });

                return Ok(shippingRepresentative);
            }
            catch (Exception ex)
            {
                return BadRequest(new { Message = $"An error occurred: {ex.Message}" });
            }
        }

        #endregion

        #region Add Shipping Representative

        [HttpPost]
        [Route("~/ShippingRepresentatives/Add")]
        [Authorize(Policy =
            $"Permission={ShippingRepresentatives.Create};" +
            $"RequiredRole={Roles.Employee};" +
            $"AllowedRole={Roles.Admin}")]
        [SwaggerOperation(
            OperationId = "PostCreateShippingRep",
            Summary = "Add a shipping representative",
            Description = "Creates a representative account. It creates the user with the `ShippingRepresentative` role, the representative profile (`DiscountType`, `CompanyPercentage`) and the links to the governorates they cover.\n" +
                          "\n" +
                          "If the generated username is already taken, a random number is added to it. Everything runs in one transaction, so a failed step saves nothing.\n" +
                          "\n" +
                          "**Access:** Admin, or an Employee with the `ShippingRepresentatives.Create` permission.\n" +
                          "\n" +
                          "**Errors:**\n" +
                          "- 400: invalid body or the account could not be created.\n" +
                          "- 201: representative created.",
            Tags = new[] { "3. Merchants & Representatives" }
        )]
        [SwaggerRequestExample(typeof(AddShippingRepresentativeDTO), typeof(AddShippingRepRequestExample))]
        [SwaggerResponseExample(StatusCodes.Status201Created, typeof(AddShippingRepSuccessExample))]
        [SwaggerResponseExample(StatusCodes.Status400BadRequest, typeof(AddShippingRepBadRequestExample))]
        [SwaggerResponseExample(StatusCodes.Status500InternalServerError, typeof(InternalServerErrorExample))]
        [ProducesResponseType(typeof(SuccessResponse), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult> Add(AddShippingRepresentativeDTO dto)
        {
            try
            {
                if (!ModelState.IsValid)
                    return BadRequest(ModelState);

                var (isSuccess, message) = await _unitOfWork.ShippingRepresentativeServices.AddShippingRepresentativeAsync(dto);
                if (!isSuccess)
                    return BadRequest(new { Message = message });

                return CreatedAtAction(nameof(GetAll), null, new { Message = message });
            }
            catch (Exception ex)
            {
                return BadRequest(new { Message = $"An error occurred: {ex.Message}" });
            }
        }

        #endregion

        #region Update Shipping Representative

        [HttpPut]
        [Route("~/ShippingRepresentatives/Update")]
        [Authorize(Policy =
            $"Permission={ShippingRepresentatives.Edit};" +
            $"RequiredRole={Roles.Employee};" +
            $"AllowedRole={Roles.Admin}")]
        [SwaggerOperation(
            OperationId = "PutUpdateShippingRep",
            Summary = "Update a shipping representative",
            Description = "Updates a representative. `Id` is required. Account fields change only when you send a value. `DiscountType` and `CompanyPercentage` are updated if sent.\n" +
                          "\n" +
                          "Governorates are only added: ids that are already linked are skipped, and nothing is removed. All changes run in one transaction.\n" +
                          "\n" +
                          "**Access:** Admin, or an Employee with the `ShippingRepresentatives.Edit` permission.\n" +
                          "\n" +
                          "**Errors:**\n" +
                          "- 400: invalid body, representative not found, or the update failed.",
            Tags = new[] { "3. Merchants & Representatives" }
        )]
        [SwaggerRequestExample(typeof(UpdateShippingRepresentativeDTO), typeof(UpdateShippingRepRequestExample))]
        [SwaggerResponseExample(StatusCodes.Status200OK, typeof(UpdateShippingRepSuccessExample))]
        [SwaggerResponseExample(StatusCodes.Status400BadRequest, typeof(UpdateShippingRepBadRequestExample))]
        [SwaggerResponseExample(StatusCodes.Status500InternalServerError, typeof(InternalServerErrorExample))]
        [ProducesResponseType(typeof(SuccessResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult> Update(UpdateShippingRepresentativeDTO dto)
        {
            try
            {
                if (!ModelState.IsValid || string.IsNullOrEmpty(dto.Id))
                    return BadRequest(new { Message = "Invalid shipping representative data." });

                var (isSuccess, message) = await _unitOfWork.ShippingRepresentativeServices.UpdateShippingRepresentativeAsync(dto);
                if (!isSuccess)
                    return BadRequest(new { Message = message });

                return Ok(new { Message = message });
            }
            catch (Exception ex)
            {
                return BadRequest(new { Message = $"An error occurred: {ex.Message}" });
            }
        }

        #endregion

        #region Delete Shipping Representative

        [HttpDelete]
        [Route("~/ShippingRepresentatives/Delete/{id}")]
        [Authorize(Policy =
            $"Permission={ShippingRepresentatives.Delete};" +
            $"RequiredRole={Roles.Employee};" +
            $"AllowedRole={Roles.Admin}")]
        [SwaggerOperation(
            OperationId = "DeleteShippingRepAccount",
            Summary = "Delete or restore a shipping representative",
            Description = "Soft delete. The `IsDeleted` flag on the representative's user account is flipped, so calling it again restores the representative. Past orders stay linked to them.\n" +
                          "\n" +
                          "**Access:** Admin, or an Employee with the `ShippingRepresentatives.Delete` permission.\n" +
                          "\n" +
                          "**Errors:**\n" +
                          "- 400: representative not found or the update failed.",
            Tags = new[] { "3. Merchants & Representatives" }
        )]
        [SwaggerResponseExample(StatusCodes.Status200OK, typeof(DeleteShippingRepSuccessExample))]
        [SwaggerResponseExample(StatusCodes.Status400BadRequest, typeof(DeleteShippingRepNotFoundExample))]
        [SwaggerResponseExample(StatusCodes.Status500InternalServerError, typeof(InternalServerErrorExample))]
        [ProducesResponseType(typeof(SuccessResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult> Delete(string id)
        {
            try
            {
                var (isSuccess, message) = await _unitOfWork.ShippingRepresentativeServices.DeleteShippingRepresentativeAsync(id);
                if (!isSuccess)
                    return BadRequest(new { Message = message });

                return Ok(new { Message = message });
            }
            catch (Exception ex)
            {
                return BadRequest(new { Message = $"An error occurred: {ex.Message}" });
            }
        }

        #endregion
    }
}
