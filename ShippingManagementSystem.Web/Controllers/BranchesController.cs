using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShippingManagementSystem.Application.Helper;
using ShippingManagementSystem.Application.UnitOfWork;
using ShippingManagementSystem.Domain.DTOs;
using ShippingManagementSystem.Domain.DTOs.BranchDTOs;
using ShippingManagementSystem.Domain.Interfaces;
using ShippingManagementSystem.Domain.Specifications.BranchSpecification;
using ShippingManagementSystem.Web.Swagger.AuthenticationExamples.Responses.Error;
using ShippingManagementSystem.Web.Swagger.BranchesExamples.Requests;
using ShippingManagementSystem.Web.Swagger.BranchesExamples.Responses.Error;
using ShippingManagementSystem.Web.Swagger.BranchesExamples.Responses.Success;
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
    public class BranchesController : ControllerBase
    {
        private readonly IUnitOfWork _unitOfWork;
       
        public BranchesController(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
        }

        #region GetAllBranches

        [HttpGet]
        [Route("~/Branches/GetAll")]
        [Authorize(Policy =
            $"Permission={Branches.View};" +
            $"RequiredRole={Roles.Employee};" +
            $"AllowedRole={Roles.Admin},{Roles.Merchant},{Roles.ShippingRepresentative}")]
        [SwaggerOperation(
            OperationId = "GetBranchesList",
            Summary = "List branches",
            Description = "Returns a paginated list of branches. You can search by name or location, filter by `CityId` and show deleted branches with `IsDeleted`. `CreationDate` is formatted as `yyyy-MM-dd` and the city name is included.\n" +
                          "\n" +
                          "The maximum `PageSize` is 10.\n" +
                          "\n" +
                          "**Access:** Admin, Merchant, Shipping Representative, or an Employee with the `Branches.View` permission.\n" +
                          "\n" +
                          "**Errors:**\n" +
                          "- 400: invalid parameters.\n" +
                          "- 500: unexpected server error.",
            Tags = new[] { "4. Setup & Pricing Data" }
        )]
        [SwaggerRequestExample(typeof(BranchParams), typeof(BranchParamsExample))]
        [SwaggerResponseExample(StatusCodes.Status200OK, typeof(GetAllBranchesSuccessExample))]
        [SwaggerResponseExample(StatusCodes.Status400BadRequest, typeof(BranchBadRequestStringExample))]
        [SwaggerResponseExample(StatusCodes.Status500InternalServerError, typeof(InternalErrorExample))]
        [ProducesResponseType(typeof(PaginationResponse<GetBranchDTO>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetAllBranches([FromQuery] BranchParams param)
        {
            try
            {
                if (param == null)
                {
                    return BadRequest("Invalid branch parameters");
                }

                var result = await _unitOfWork.BranchService.GetAllBranchesAsync(param);
                return Ok(result);
            }
            catch (ValidationException ex)
            {
                return BadRequest($"Validation error: {ex.Message}");
            }
            catch (Exception ex)
            {
                // Log exception here (e.g., using ILogger)
                return StatusCode(500, "An unexpected error occurred while retrieving branches");
            }
        }

        #endregion

        #region GetBranchById

        [HttpGet]
        [Route("~/Branches/GetById/{id}")]
        [Authorize(Policy =
            $"Permission={Branches.View};" +
            $"RequiredRole={Roles.Employee};" +
            $"AllowedRole={Roles.Admin},{Roles.Merchant},{Roles.ShippingRepresentative}")]
        [SwaggerOperation(
            OperationId = "GetBranchDetails",
            Summary = "Get a branch by id",
            Description = "Returns one branch with its location, creation date and city name.\n" +
                          "\n" +
                          "**Access:** Admin, Merchant, Shipping Representative, or an Employee with the `Branches.View` permission.\n" +
                          "\n" +
                          "**Errors:**\n" +
                          "- 400: id is zero or negative (`Invalid branch ID`).\n" +
                          "- 404: branch not found.\n" +
                          "- 500: unexpected server error.\n" +
                          "\n" +
                          "Errors are plain text.",
            Tags = new[] { "4. Setup & Pricing Data" }
        )]
        [SwaggerResponseExample(StatusCodes.Status200OK, typeof(GetBranchByIdSuccessExample))]
        [SwaggerResponseExample(StatusCodes.Status404NotFound, typeof(BranchNotFoundStringExample))]
        [SwaggerResponseExample(StatusCodes.Status400BadRequest, typeof(BranchCreateBadRequestExample))]
        [SwaggerResponseExample(StatusCodes.Status500InternalServerError, typeof(InternalErrorExample))]
        [ProducesResponseType(typeof(GetBranchDTO), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(string), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(string), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(string), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetBranchById(int id)
        {
            try
            {
                if (id <= 0)
                {
                    return BadRequest("Invalid branch ID");
                }

                var branch = await _unitOfWork.BranchService.GetBranchByIdAsync(id);
                if (branch == null)
                {
                    return NotFound($"Branch with ID {id} not found");
                }

                return Ok(branch);
            }
            catch (Exception ex)
            {
                // Log exception here
                return StatusCode(500, $"An error occurred while retrieving branch with ID {id}");
            }
        }

        #endregion

        #region CreateBranch

        [HttpPost]
        [Route("~/Branches/Create")]
        [Authorize(Policy =
            $"Permission={Branches.Create};" +
            $"RequiredRole={Roles.Employee};" +
            $"AllowedRole={Roles.Admin}")]
        [SwaggerOperation(
            OperationId = "PostCreateBranch",
            Summary = "Create a branch",
            Description = "Creates a branch in an existing city. The creation date is set automatically and the branch starts as active.\n" +
                          "\n" +
                          "On success the response is a text message: `Branch '{Name}' created successfully`.\n" +
                          "\n" +
                          "**Access:** Admin, or an Employee with the `Branches.Create` permission.\n" +
                          "\n" +
                          "**Errors:**\n" +
                          "- 400: city not found, empty body, or `Name` or `Location` is invalid.\n" +
                          "- 500: unexpected server error.\n" +
                          "\n" +
                          "Errors are plain text.",
            Tags = new[] { "4. Setup & Pricing Data" }
        )]
        [SwaggerRequestExample(typeof(CreateBranchDTO), typeof(CreateBranchRequestExample))]
        [SwaggerResponseExample(StatusCodes.Status200OK, typeof(BranchCreateSuccessStringExample))]
        [SwaggerResponseExample(StatusCodes.Status400BadRequest, typeof(BranchCreateErrorStringExample))]
        [SwaggerResponseExample(StatusCodes.Status500InternalServerError, typeof(InternalErrorExample))]
        [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(string), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(string), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> CreateBranch([FromBody] CreateBranchDTO branchDTO)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(ModelState);
                }

                if (branchDTO == null)
                {
                    return BadRequest("Branch data is required");
                }

                var result = await _unitOfWork.BranchService.CreateBranchAsync(branchDTO);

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
                return StatusCode(500, "An error occurred while creating the branch");
            }
        }
        #endregion

        #region UpdateBranch

        [HttpPut]
        [Route("~/Branches/Update/{id}")]
        [Authorize(Policy =
            $"Permission={Branches.Edit};" +
            $"RequiredRole={Roles.Employee};" +
            $"AllowedRole={Roles.Admin}")]
        [SwaggerOperation(
            OperationId = "PutUpdateBranch",
            Summary = "Update a branch",
            Description = "Partial update. `Name` and `Location` change only if you send a non-empty value. `CityId` changes only if it is greater than 0. The creation date never changes.\n" +
                          "\n" +
                          "**Access:** Admin, or an Employee with the `Branches.Edit` permission.\n" +
                          "\n" +
                          "**Errors:**\n" +
                          "- 400: id is zero or negative, branch not found, or a validation error.\n" +
                          "\n" +
                          "Errors are plain text.",
            Tags = new[] { "4. Setup & Pricing Data" }
        )]
        [SwaggerRequestExample(typeof(BranchDTO), typeof(UpdateBranchRequestExample))]
        [SwaggerResponseExample(StatusCodes.Status200OK, typeof(BranchUpdateSuccessStringExample))]
        [SwaggerResponseExample(StatusCodes.Status400BadRequest, typeof(BranchUpdateErrorStringExample))]
        [SwaggerResponseExample(StatusCodes.Status500InternalServerError, typeof(InternalErrorExample))]
        [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(string), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(string), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> UpdateBranch(int id, [FromBody] BranchDTO branchDTO)
        {
            try
            {
                if (id <= 0)
                {
                    return BadRequest("Invalid branch ID");
                }

                if (!ModelState.IsValid)
                {
                    return BadRequest(ModelState);
                }

                if (branchDTO == null)
                {
                    return BadRequest("Branch data is required");
                }

                var result = await _unitOfWork.BranchService.UpdateBranchAsync(id, branchDTO);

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
                return StatusCode(500, $"An error occurred while updating branch with ID {id}");
            }
        }

        #endregion

        #region DeleteBranch

        [HttpDelete]
        [Route("~/Branches/Delete/{id}")]
        [Authorize(Policy =
            $"Permission={Branches.Delete};" +
            $"RequiredRole={Roles.Employee};" +
            $"AllowedRole={Roles.Admin}")]
        [SwaggerOperation(
            OperationId = "DeleteBranchStatus",
            Summary = "Delete or restore a branch",
            Description = "Soft delete. The `IsDeleted` flag is flipped, so calling it again restores the branch. Orders that point to the branch are not affected.\n" +
                          "\n" +
                          "**Access:** Admin, or an Employee with the `Branches.Delete` permission.\n" +
                          "\n" +
                          "**Errors:**\n" +
                          "- 400: id is zero or negative.\n" +
                          "- 404: branch not found.\n" +
                          "- 500: unexpected server error.\n" +
                          "\n" +
                          "Errors are plain text.",
            Tags = new[] { "4. Setup & Pricing Data" }
        )]
        [SwaggerResponseExample(StatusCodes.Status200OK, typeof(BranchDeleteSuccessStringExample))]
        [SwaggerResponseExample(StatusCodes.Status404NotFound, typeof(BranchDeleteNotFoundStringExample))]
        [SwaggerResponseExample(StatusCodes.Status500InternalServerError, typeof(InternalErrorExample))]
        [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(string), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(string), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(string), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> DeleteBranch(int id)
        {
            try
            {
                if (id <= 0)
                {
                    return BadRequest("Invalid branch ID");
                }

                var result = await _unitOfWork.BranchService.DeleteBranchAsync(id);

                if (!result.IsSuccess)
                {
                    return NotFound(result.Message);
                }

                return Ok(result.Message);
            }
            catch (Exception ex)
            {
                // Log exception here
                return StatusCode(500, $"An error occurred while deleting branch with ID {id}");
            }
        }
        #endregion

        #region DeleteBranch

        //[HttpDelete]
        //[Route("~/Branches/HardDelete/{id}")]
        //[Authorize(Policy =
        //    $"Permission={Branches.Delete};" +
        //    $"RequiredRole={Roles.Employee};" +
        //    $"AllowedRole={Roles.Admin}")]
        //public async Task<IActionResult> HardDelete(int id)
        //{
        //    try
        //    {
        //        if (id <= 0)
        //        {
        //            return BadRequest("Invalid branch ID");
        //        }

        //        var result = await _unitOfWork.BranchService.Delete(id);

        //        if (!result.IsSuccess)
        //        {
        //            return NotFound(result.Message);
        //        }

        //        return Ok(result.Message);
        //    }
        //    catch (Exception ex)
        //    {
        //        // Log exception here
        //        return StatusCode(500, $"An error occurred while deleting branch with ID {id}");
        //    }
        //}
        #endregion

    }
}
