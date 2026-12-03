using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShippingManagementSystem.Application.Helper;
using ShippingManagementSystem.Application.UnitOfWork;
using ShippingManagementSystem.Domain.DTOs.StandardDTOs;
using ShippingManagementSystem.Domain.Interfaces;
using ShippingManagementSystem.Web.Swagger.GroupsExamples.Responses.Error;
using ShippingManagementSystem.Web.Swagger.StandardExamples.Requests;
using ShippingManagementSystem.Web.Swagger.StandardExamples.Responses.Error;
using ShippingManagementSystem.Web.Swagger.StandardExamples.Responses.Success;
using Swashbuckle.AspNetCore.Annotations;
using Swashbuckle.AspNetCore.Filters;
using System.Threading.Tasks;

namespace ShippingManagementSystem.Web.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class StandardsController : ControllerBase
    {
        private readonly IUnitOfWork _unitOfWork;

        public StandardsController(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        [HttpPut]
        [Route("~/Standard/Update/{id}")]
        [Authorize(Policy =
            $"Permission={Settings.Edit};" +
            $"RequiredRole={Roles.Employee};" +
            $"AllowedRole={Roles.Admin}")]
        [SwaggerOperation(
            OperationId = "PutUpdateShippingStandard",
            Summary = "Update the global pricing settings",
            Description = "Updates the settings used in the fee calculation. Fields you send as `null` or leave out keep their value.\n" +
                          "\n" +
                          "- `StandardWeight`: the weight included in the base fee.\n" +
                          "- `KGprice`: the price for each extra kg above that weight.\n" +
                          "- `VillagePrice`: the fixed fee for deliveries to villages.\n" +
                          "\n" +
                          "New orders use the new values. Existing orders keep the fee they were created with.\n" +
                          "\n" +
                          "**Access:** Admin, or an Employee with the `Settings.Edit` permission.\n" +
                          "\n" +
                          "**Errors:**\n" +
                          "- 400: settings record not found, or invalid values.\n" +
                          "- 500: unexpected server error.",
            Tags = new[] { "4. Setup & Pricing Data" }
        )]
        [SwaggerRequestExample(typeof(UpdateStandardDTO), typeof(UpdateStandardRequestExample))]
        [SwaggerResponseExample(StatusCodes.Status200OK, typeof(StandardUpdateSuccessExample))]
        [SwaggerResponseExample(StatusCodes.Status400BadRequest, typeof(StandardUpdateErrorExample))]
        [SwaggerResponseExample(StatusCodes.Status500InternalServerError, typeof(GroupByIdErrorExample))]
        [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(string), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(string), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> UpdateStandard(int id, [FromBody] UpdateStandardDTO standardDTO)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);
            
            var result = await _unitOfWork.standardServices.UpdateStandardAsync(id, standardDTO);
            
            if (!result.IsSuccess)
                return BadRequest(result.Message);
                
            return Ok(result.Message);
        }

        [HttpGet]
        [Route("~/Standard/GetSetting")]
        [Authorize(Policy =
            $"Permission={Settings.View};" +
            $"RequiredRole={Roles.Employee};" +
            $"AllowedRole={Roles.Admin},{Roles.Merchant},{Roles.ShippingRepresentative}")]
        [SwaggerOperation(
            OperationId = "GetShippingStandards",
            Summary = "Get the global pricing settings",
            Description = "Returns the global settings used in the fee calculation: `StandardWeight`, `KGprice` and `VillagePrice`. The response is a list.\n" +
                          "\n" +
                          "**Access:** Admin, Merchant, Shipping Representative, or an Employee with the `Settings.View` permission.\n" +
                          "\n" +
                          "**Errors:**\n" +
                          "- 404: no settings found.\n" +
                          "- 500: unexpected server error.",
            Tags = new[] { "4. Setup & Pricing Data" }
        )]
        [SwaggerResponseExample(StatusCodes.Status200OK, typeof(GetSettingsSuccessExample))]
        [SwaggerResponseExample(StatusCodes.Status404NotFound, typeof(SettingsNotFoundExample))]
        [SwaggerResponseExample(StatusCodes.Status500InternalServerError, typeof(GroupByIdErrorExample))]
        [ProducesResponseType(typeof(List<StandardDTO>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(string), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(string), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetSetting()
        {
            var standards = await _unitOfWork.standardServices.GetSettingAsync();

            if (standards == null || standards.Count == 0)
                return NotFound("No standards found");

            return Ok(standards);
        }
    }
} 
