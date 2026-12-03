using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ShippingManagementSystem.Application.UnitOfWork;
using ShippingManagementSystem.Domain.DTOs.DashboardDTOs;
using ShippingManagementSystem.Web.Swagger.DashboardExamples.Responses.Success;
using ShippingManagementSystem.Web.Swagger.DashboardExamples.Responses.Success.ShippingManagementSystem.Web.Swagger.Examples;
using Swashbuckle.AspNetCore.Annotations;
using Swashbuckle.AspNetCore.Filters;

namespace ShippingManagementSystem.Web.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class DashboardController : ControllerBase
    {

        private readonly IUnitOfWork _unitOfWork;
        public DashboardController(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        }

        [HttpGet("~/Dashboard")]
        [SwaggerOperation(
            OperationId = "GetDashboardAnalytics",
            Summary = "Get dashboard statistics",
            Description = "Returns the numbers for the dashboard: totals, revenue and average shipping cost, the order count by state (for pie charts), a 12-month distribution (for line charts) and efficiency figures.\n" +
                          "\n" +
                          "Fields that start with `Change` compare this month with the previous month.\n" +
                          "\n" +
                          "Without `userId` the numbers cover the whole system. With the id of a merchant or representative, they cover that user only. Dates use UTC. Deleted orders are not counted.\n" +
                          "\n" +
                          "**Access:** Public. No token needed. (There is no `[Authorize]` attribute on this endpoint.)\n" +
                          "\n" +
                          "**Errors:**\n" +
                          "- 500: unexpected server error. The body is plain text.",
            Tags = new[] { "5. Staff, Groups & Dashboard" }
        )]
        [SwaggerResponseExample(StatusCodes.Status200OK, typeof(DashboardSummarySuccessExample))]
        [SwaggerResponseExample(StatusCodes.Status500InternalServerError, typeof(DashboardInternalErrorExample))]
        [ProducesResponseType(typeof(DashboardSummaryDTO), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(string), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetDashboardSummary([FromQuery]string? userId)
        {
            try
            {
                var summary = await _unitOfWork.DashboardService.GetDashboardSummaryAsync(userId);
                return Ok(summary);
            }
            catch (Exception ex)
            {
                // Log exception here (e.g., using ILogger)
                return StatusCode(500, "An unexpected error occurred while retrieving the dashboard summary: " + ex.Message);
                //"An unexpected error occurred while retrieving the dashboard summary"
            }
        }
    }
}
