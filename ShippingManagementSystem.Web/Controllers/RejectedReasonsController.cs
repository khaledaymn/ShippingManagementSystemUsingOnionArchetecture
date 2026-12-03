using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShippingManagementSystem.Application.Helper;
using ShippingManagementSystem.Application.UnitOfWork;
using ShippingManagementSystem.Domain.DTOs;
using ShippingManagementSystem.Domain.DTOs.RejectedReasonDTOs;
using ShippingManagementSystem.Domain.Interfaces;
using ShippingManagementSystem.Domain.Specifications.RejectedReasonSpecification;
using ShippingManagementSystem.Web.Swagger.RejectedReasonsExamples.Requests;
using ShippingManagementSystem.Web.Swagger.RejectedReasonsExamples.Responses.Error;
using ShippingManagementSystem.Web.Swagger.RejectedReasonsExamples.Responses.Success;
using Swashbuckle.AspNetCore.Annotations;
using Swashbuckle.AspNetCore.Filters;
using System.Threading.Tasks;

namespace ShippingManagementSystem.Web.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    //[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class RejectedReasonsController : ControllerBase
    {
        private readonly IUnitOfWork _uniteOfWork;

        public RejectedReasonsController(IUnitOfWork uniteOfWork)
        {
            _uniteOfWork = uniteOfWork;
        }

        #region Get All Rejected Reasons
        [HttpGet]
        [Route("~/RejectedReasons/GetAll")]
        //[Authorize(Policy = RejectedReasons.View)]
        [SwaggerOperation(
            OperationId = "GetRejectedReasonsList",
            Summary = "List rejection reasons",
            Description = "Returns a paginated list of the reasons used when a delivery is rejected or fails. You can search the text, show deleted reasons with `IsDeleted` and sort. The maximum `PageSize` is 100.\n" +
                          "\n" +
                          "**Access:** Public. No token needed. (The authorization attributes are commented out in the code.)\n" +
                          "\n" +
                          "**Errors:**\n" +
                          "- 400: invalid parameters.\n" +
                          "- 500: unexpected server error.\n" +
                          "\n" +
                          "Errors are plain text.",
            Tags = new[] { "4. Setup & Pricing Data" }
        )]
        [SwaggerRequestExample(typeof(RejectedReasonParams), typeof(RejectedReasonParamsExample))]
        [SwaggerResponseExample(StatusCodes.Status200OK, typeof(GetAllRejectedReasonsSuccessExample))]
        [SwaggerResponseExample(StatusCodes.Status400BadRequest, typeof(RejectedReasonBadRequestExample))]
        [SwaggerResponseExample(StatusCodes.Status500InternalServerError, typeof(RejectedReasonInternalErrorExample))]
        [ProducesResponseType(typeof(PaginationResponse<RejectedReasonDTO>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(string), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(string), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetAllRejectedReasons([FromQuery] RejectedReasonParams param)
        {
            var result = await _uniteOfWork.RejectedReasonService.GetAllRejectedReasonsAsync(param);
            return Ok(result);
        }
        #endregion

        #region Get Rejected Reason By ID
        [HttpGet]
        [Route("~/RejectedReasons/GetRejectedReasonById/{id}")]
        [SwaggerOperation(
            OperationId = "GetRejectedReasonDetails",
            Summary = "Get a rejection reason by id",
            Description = "Returns one rejection reason.\n" +
                          "\n" +
                          "**Access:** Public. No token needed.\n" +
                          "\n" +
                          "**Errors:**\n" +
                          "- 400: id is zero or negative.\n" +
                          "- 404: reason not found.\n" +
                          "- 500: unexpected server error.\n" +
                          "\n" +
                          "Errors are plain text.",
            Tags = new[] { "4. Setup & Pricing Data" }
        )]
        [SwaggerResponseExample(StatusCodes.Status200OK, typeof(GetRejectedReasonByIdSuccessExample))]
        [SwaggerResponseExample(StatusCodes.Status404NotFound, typeof(RejectedReasonNotFoundExample))]
        [SwaggerResponseExample(StatusCodes.Status500InternalServerError, typeof(RejectedReasonByIdInternalErrorExample))]
        [ProducesResponseType(typeof(RejectedReasonDTO), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(string), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(string), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(string), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetRejectedReasonById(int id)
        {
            var rejectedReason = await _uniteOfWork.RejectedReasonService.GetRejectedReasonByIdAsync(id);
            if (rejectedReason == null)
                return NotFound($"Rejected reason with ID {id} not found");
            
            return Ok(rejectedReason);
        }
        #endregion

        #region Create Rejected Reason
        [HttpPost]
        [Route("~/RejectedReasons/CreateRejectedReason")]
        //[Authorize(Policy = RejectedReasons.Create)]
        [SwaggerOperation(
            OperationId = "PostCreateRejectedReason",
            Summary = "Create a rejection reason",
            Description = "Adds a rejection reason. The text is required and can be at most 500 characters. The new reason is active. On success the response is a text message.\n" +
                          "\n" +
                          "**Access:** Public. No token needed.\n" +
                          "\n" +
                          "**Errors:**\n" +
                          "- 400: text is missing or too long, or saving failed.\n" +
                          "- 500: unexpected server error.",
            Tags = new[] { "4. Setup & Pricing Data" }
        )]
        [SwaggerRequestExample(typeof(CreateRejectedReasonDTO), typeof(CreateRejectedReasonRequestExample))]
        [SwaggerResponseExample(StatusCodes.Status200OK, typeof(RejectedReasonCreateSuccessExample))]
        [SwaggerResponseExample(StatusCodes.Status400BadRequest, typeof(RejectedReasonCreateBadRequestExample))]
        [SwaggerResponseExample(StatusCodes.Status500InternalServerError, typeof(RejectedReasonCreateInternalErrorExample))]
        [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(string), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(string), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> CreateRejectedReason([FromBody] CreateRejectedReasonDTO rejectedReasonDTO)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);
            
            var result = await _uniteOfWork.RejectedReasonService.CreateRejectedReasonAsync(rejectedReasonDTO);
            
            if (!result.IsSuccess)
                return BadRequest(result.Message);
                
            return Ok(result.Message);
        }
        #endregion

        #region Update Rejected Reason
        [HttpPut]
        [Route("~/RejectedReasons/UpdateRejectedReason/{id}")]
        //[Authorize(Policy = RejectedReasons.Edit)]
        [SwaggerOperation(
            OperationId = "PutUpdateRejectedReason",
            Summary = "Update a rejection reason",
            Description = "Changes the text of a reason. The text is only changed if you send a non-empty value. It can be at most 500 characters. The change shows everywhere the reason is used.\n" +
                          "\n" +
                          "**Access:** Public. No token needed.\n" +
                          "\n" +
                          "**Errors:**\n" +
                          "- 400: text too long or reason not found.\n" +
                          "- 500: unexpected server error.",
            Tags = new[] { "4. Setup & Pricing Data" }
        )]
        [SwaggerRequestExample(typeof(RejectedReasonDTO), typeof(UpdateRejectedReasonRequestExample))]
        [SwaggerResponseExample(StatusCodes.Status200OK, typeof(RejectedReasonUpdateSuccessExample))]
        [SwaggerResponseExample(StatusCodes.Status400BadRequest, typeof(RejectedReasonUpdateBadRequestExample))]
        [SwaggerResponseExample(StatusCodes.Status500InternalServerError, typeof(RejectedReasonUpdateInternalErrorExample))]
        [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(string), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(string), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> UpdateRejectedReason(int id, [FromBody] RejectedReasonDTO rejectedReasonDTO)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);
            
            var result = await _uniteOfWork.RejectedReasonService.UpdateRejectedReasonAsync(id, rejectedReasonDTO);
            
            if (!result.IsSuccess)
                return BadRequest(result.Message);
                
            return Ok(result.Message);
        }
        #endregion

        #region Delete Rejected Reason
        [HttpDelete]
        [Route("~/RejectedReasons/DeleteRejectedReason/{id}")]
        //[Authorize(Policy = RejectedReasons.Delete)]
        [SwaggerOperation(
            OperationId = "DeleteRejectedReasonRecord",
            Summary = "Delete a rejection reason",
            Description = "Deletes the reason from the database. This is a real delete and cannot be undone. If orders still use the reason, the database can refuse and the call returns a 500 error.\n" +
                          "\n" +
                          "**Access:** Public. No token needed.\n" +
                          "\n" +
                          "**Errors:**\n" +
                          "- 404: reason not found.\n" +
                          "- 500: database error, for example the reason is still in use.",
            Tags = new[] { "4. Setup & Pricing Data" }
        )]
        [SwaggerResponseExample(StatusCodes.Status200OK, typeof(RejectedReasonDeleteSuccessExample))]
        [SwaggerResponseExample(StatusCodes.Status404NotFound, typeof(RejectedReasonDeleteNotFoundExample))]
        [SwaggerResponseExample(StatusCodes.Status500InternalServerError, typeof(RejectedReasonDeleteInternalErrorExample))]
        [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(string), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(string), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> DeleteRejectedReason(int id)
        {
            var result = await _uniteOfWork.RejectedReasonService.DeleteRejectedReasonAsync(id);
            
            if (!result.IsSuccess)
                return NotFound(result.Message);
                
            return Ok(result.Message);
        }
        #endregion
    }
} 
