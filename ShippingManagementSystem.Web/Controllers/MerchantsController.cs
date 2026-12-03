using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ShippingManagementSystem.Application.Helper;
using ShippingManagementSystem.Application.UnitOfWork;
using ShippingManagementSystem.Domain.DTOs;
using ShippingManagementSystem.Domain.DTOs.MerchantDtos;
using ShippingManagementSystem.Domain.DTOs.MerchantDTOs;
using ShippingManagementSystem.Domain.Interfaces;
using ShippingManagementSystem.Domain.Specifications.CustomSpecification.MerchantSpecification;
using ShippingManagementSystem.Web.Swagger.AuthenticationExamples.Responses.Error;
using ShippingManagementSystem.Web.Swagger.MerchantsExamples.Requests;
using ShippingManagementSystem.Web.Swagger.MerchantsExamples.Responses.Error;
using ShippingManagementSystem.Web.Swagger.MerchantsExamples.Responses.Success;
using ShippingManagementSystem.Web.Swagger.Schemas;
using Swashbuckle.AspNetCore.Annotations;
using Swashbuckle.AspNetCore.Filters;

namespace ShippingManagementSystem.Web.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class MerchantsController : ControllerBase
    {
        private readonly IUnitOfWork _unitOfWork;

        public MerchantsController(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        #region Get All Merchants
        [HttpGet]
        [Route("~/Merchants/GetAll")]
        [Authorize(Policy =
                    $"Permission={Merchants.View};" +
                    $"RequiredRole={Roles.Employee};" +
                    $"AllowedRole={Roles.Admin}")]
        [SwaggerOperation(
            OperationId = "GetMerchantsList",
            Summary = "List merchants",
            Description = "Returns a paginated list of merchants. Each merchant has the account details (name, email, phone, address, start date), store details (store name, special pickup fee, rejected order percentage), assigned branches and special city prices.\n" +
                          "\n" +
                          "You can search, filter by active or deleted and sort by name, store name or start date.\n" +
                          "\n" +
                          "**Access:** Admin, or an Employee with the `Merchants.View` permission.",
            Tags = new[] { "3. Merchants & Representatives" }
        )]
        [SwaggerRequestExample(typeof(MerchantParams), typeof(MerchantParamsExample))]
        [SwaggerResponseExample(StatusCodes.Status200OK, typeof(GetAllMerchantsSuccessExample))]
        [SwaggerResponseExample(StatusCodes.Status400BadRequest, typeof(GetMerchantsBadRequestExample))]
        [SwaggerResponseExample(StatusCodes.Status500InternalServerError, typeof(InternalErrorExample))]
        [ProducesResponseType(typeof(PaginationResponse<MerchantDTO>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult> GetAll([FromQuery] MerchantParams param)
        {
            try
            {
                var result = await _unitOfWork.MerchantService.GetAllMerchantsAsync(param);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(new { Message = $"An error occurred: {ex.Message}" });
            }
        }

        #endregion

        #region Add Merchant

        [HttpPost]
        [Route("~/Merchants/Add")]
        [Authorize(Policy =
            $"Permission={Merchants.Create};" +
            $"RequiredRole={Roles.Employee};" +
            $"AllowedRole={Roles.Admin}")]
        [SwaggerOperation(
            OperationId = "PostCreateMerchant",
            Summary = "Add a merchant",
            Description = "Creates a merchant account. It creates the user with the `Merchant` role, the merchant profile, the branch links and, if you send them, special prices for cities.\n" +
                          "\n" +
                          "Everything runs in one transaction. If any step fails (for example a weak password), nothing is saved. The email must not be used already.\n" +
                          "\n" +
                          "**Access:** Admin, or an Employee with the `Merchants.Create` permission.\n" +
                          "\n" +
                          "**Errors:**\n" +
                          "- 400: invalid body, email already used, or the account could not be created.\n" +
                          "- 201: merchant created.",
            Tags = new[] { "3. Merchants & Representatives" }
        )]
        [SwaggerRequestExample(typeof(AddMerchantDTO), typeof(AddMerchantRequestExample))]
        [SwaggerResponseExample(StatusCodes.Status201Created, typeof(AddMerchantSuccessExample))]
        [SwaggerResponseExample(StatusCodes.Status400BadRequest, typeof(AddMerchantBadRequestExample))]
        [SwaggerResponseExample(StatusCodes.Status500InternalServerError, typeof(InternalErrorExample))]
        [ProducesResponseType(typeof(SuccessResponse), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult> Add(AddMerchantDTO dto)
        {
            try
            {
                if (!ModelState.IsValid)
                    return BadRequest(ModelState);

                var (isSuccess, message) = await _unitOfWork.MerchantService.AddMerchantAsync(dto);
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

        #region Update Merchant

        [HttpPut]
        [Route("~/Merchants/Update")]
        [Authorize(Policy =
            $"Permission={Merchants.Edit};" +
            $"RequiredRole={Roles.Employee};" +
            $"AllowedRole={Roles.Admin}")]
        [SwaggerOperation(
            OperationId = "PutUpdateMerchant",
            Summary = "Update a merchant",
            Description = "Updates a merchant. Account fields (name, email, phone) change only when you send a value. Store settings are updated directly.\n" +
                          "\n" +
                          "Branches and special prices are replaced, not merged. The old list is deleted and the list in the request is saved. Sending an empty list clears them. All changes run in one transaction.\n" +
                          "\n" +
                          "**Access:** Admin, or an Employee with the `Merchants.Edit` permission.\n" +
                          "\n" +
                          "**Errors:**\n" +
                          "- 400: invalid body, merchant not found, or the update failed.",
            Tags = new[] { "3. Merchants & Representatives" }
        )]
        [SwaggerRequestExample(typeof(UpdateMerchantDTO), typeof(UpdateMerchantRequestExample))]
        [SwaggerResponseExample(StatusCodes.Status200OK, typeof(UpdateMerchantSuccessExample))]
        [SwaggerResponseExample(StatusCodes.Status400BadRequest, typeof(UpdateMerchantNotFoundExample))]
        [SwaggerResponseExample(StatusCodes.Status500InternalServerError, typeof(InternalServerErrorExample))]
        [ProducesResponseType(typeof(SuccessResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult> Update(UpdateMerchantDTO dto)
        {
            try
            {
                if (!ModelState.IsValid || string.IsNullOrEmpty(dto.Id))
                    return BadRequest(new { Message = "Invalid merchant data." });

                var (isSuccess, message) = await _unitOfWork.MerchantService.UpdateMerchantAsync(dto);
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

        #region Delete Merchant

        [HttpDelete]
        [Route("~/Merchants/Delete/{id}")]
        [Authorize(Policy =
            $"Permission={Merchants.Delete};" +
            $"RequiredRole={Roles.Employee};" +
            $"AllowedRole={Roles.Admin}")]
        [SwaggerOperation(
            OperationId = "DeleteMerchantAccount",
            Summary = "Delete or restore a merchant",
            Description = "Soft delete. The `IsDeleted` flag on the merchant's user account is flipped, so calling it again restores the merchant. Orders, branches and special prices are kept.\n" +
                          "\n" +
                          "**Access:** Admin, or an Employee with the `Merchants.Delete` permission.\n" +
                          "\n" +
                          "**Errors:**\n" +
                          "- 400: merchant not found or the update failed.",
            Tags = new[] { "3. Merchants & Representatives" }
        )]
        [SwaggerResponseExample(StatusCodes.Status200OK, typeof(DeleteMerchantSuccessExample))]
        [SwaggerResponseExample(StatusCodes.Status400BadRequest, typeof(DeleteMerchantNotFoundExample))]
        [SwaggerResponseExample(StatusCodes.Status500InternalServerError, typeof(InternalServerErrorExample))]
        [ProducesResponseType(typeof(SuccessResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult> Delete(string id)
        {
            try
            {
                var (isSuccess, message) = await _unitOfWork.MerchantService.DeleteMerchantAsync(id);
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

        #region Get Merchant By Id

        [HttpGet]
        [Route("~/Merchants/GetById/{id}")]
        [Authorize(Policy =
            $"Permission={Merchants.View};" +
            $"RequiredRole={Roles.Employee};" +
            $"AllowedRole={Roles.Admin}")]
        [SwaggerOperation(
            OperationId = "GetMerchantDetailedProfile",
            Summary = "Get a merchant by id",
            Description = "Returns one merchant with account details, store settings, assigned branches and special city prices.\n" +
                          "\n" +
                          "**Access:** Admin, or an Employee with the `Merchants.View` permission.\n" +
                          "\n" +
                          "**Errors:**\n" +
                          "- 404: merchant not found.",
            Tags = new[] { "3. Merchants & Representatives" }
        )]
        [SwaggerResponseExample(StatusCodes.Status200OK, typeof(GetMerchantByIdSuccessExample))]
        [SwaggerResponseExample(StatusCodes.Status404NotFound, typeof(MerchantNotFoundExample))]
        [SwaggerResponseExample(StatusCodes.Status500InternalServerError, typeof(InternalServerErrorExample))]
        [ProducesResponseType(typeof(MerchantDTO), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<MerchantDTO>> GetById(string id)
        {
            try
            {
                var merchant = await _unitOfWork.MerchantService.GetMerchantByIdAsync(id);

                if (merchant == null)
                    return NotFound(new { Message = "Merchant not found." });

                return Ok(merchant);
            }
            catch (Exception ex)
            {
                return BadRequest(new { Message = $"An error occurred: {ex.Message}" });
            }
        }

        #endregion

    }
}
