using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShippingManagementSystem.Application.Helper;
using ShippingManagementSystem.Application.UnitOfWork;
using ShippingManagementSystem.Domain.DTOs;
using ShippingManagementSystem.Domain.DTOs.GroupDTOs;
using ShippingManagementSystem.Domain.Specifications.GroupSpecification;
using ShippingManagementSystem.Web.Swagger.GroupsExamples.Requests;
using ShippingManagementSystem.Web.Swagger.GroupsExamples.Responses.Error;
using ShippingManagementSystem.Web.Swagger.GroupsExamples.Responses.Success;
using Swashbuckle.AspNetCore.Annotations;
using Swashbuckle.AspNetCore.Filters;
using System.Threading.Tasks;

namespace ShippingManagementSystem.Web.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class GroupsController : ControllerBase
    {
        private readonly IUnitOfWork _unitOfWork;

        public GroupsController(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        #region Get All
        [HttpGet]
        [Route("~/Group/GetAll")]
        [Authorize(Policy =
            $"Permission={Permissions.View};" +
            $"RequiredRole={Roles.Employee};" +
            $"AllowedRole={Roles.Admin}")]
        [SwaggerOperation(
            OperationId = "GetPermissionGroupsList",
            Summary = "List permission groups",
            Description = "Returns a paginated list of permission groups. You can search by name, filter by creation date (`FromDate`, `ToDate`) and sort, for example `name_asc` or `date_desc`. The default page size is 100.\n" +
                          "\n" +
                          "The list is used when you create or update an employee.\n" +
                          "\n" +
                          "**Access:** Admin, or an Employee with the `Permissions.View` permission.\n" +
                          "\n" +
                          "**Errors:**\n" +
                          "- 400: error while loading, or an invalid sort value.\n" +
                          "\n" +
                          "Errors are plain text.",
            Tags = new[] { "5. Staff, Groups & Dashboard" }
        )]
        [SwaggerRequestExample(typeof(GroupParams), typeof(GroupParamsExample))]
        [SwaggerResponseExample(StatusCodes.Status200OK, typeof(GetAllGroupsSuccessExample))]
        [SwaggerResponseExample(StatusCodes.Status400BadRequest, typeof(GroupErrorStringExample))]
        [SwaggerResponseExample(StatusCodes.Status500InternalServerError, typeof(GroupInternalServerErrorExample))]
        [ProducesResponseType(typeof(PaginationResponse<GroupDTO>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(string), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(string), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetAllGroups([FromQuery] GroupParams param)
        {
            try
            {
                var result = await _unitOfWork.GroupService.GetAllGroupsAsync(param);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error retrieving groups: {ex.Message}");
            }
        }
        #endregion

        #region Get By Id
        [HttpGet]
        [Route("~/Group/GetById/{id}")]
        [Authorize(Policy =
            $"Permission={Permissions.View};" +
            $"RequiredRole={Roles.Employee};" +
            $"AllowedRole={Roles.Admin}")]
        [SwaggerOperation(
            OperationId = "GetPermissionGroupDetails",
            Summary = "Get a permission group by id",
            Description = "Returns one group with its `Permissions` map. The map is `{ moduleName: [permissionIds] }`, where the ids are the values of the `Permission` enum. `Date` is formatted as `dd/MM/yyyy`.\n" +
                          "\n" +
                          "**Access:** Admin, or an Employee with the `Permissions.View` permission.\n" +
                          "\n" +
                          "**Errors:**\n" +
                          "- 400: error while loading.\n" +
                          "- 404: group not found.\n" +
                          "\n" +
                          "Errors are plain text.",
            Tags = new[] { "5. Staff, Groups & Dashboard" }
        )]
        [SwaggerResponseExample(StatusCodes.Status200OK, typeof(GetGroupByIdSuccessExample))]
        [SwaggerResponseExample(StatusCodes.Status400BadRequest, typeof(GroupByIdErrorExample))]
        [SwaggerResponseExample(StatusCodes.Status404NotFound, typeof(GroupNotFoundStringExample))]
        [SwaggerResponseExample(StatusCodes.Status500InternalServerError, typeof(GroupByIdErrorExample))]
        [ProducesResponseType(typeof(GroupPermissionsDTO), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(string), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(string), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(string), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetGroupById(int id)
        {
            try
            {
                var group = await _unitOfWork.GroupService.GetGroupByIdAsync(id);
                if (group == null)
                    return NotFound($"Group with ID {id} not found");

                return Ok(group);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error retrieving group: {ex.Message}");
            }
        }

        #endregion

        #region Create Group

        [HttpPost]
        [Route("~/Group/Create")]
        [Authorize(Policy =
            $"Permission={Permissions.Create};" +
            $"RequiredRole={Roles.Employee};" +
            $"AllowedRole={Roles.Admin}")]
        [SwaggerOperation(
            OperationId = "PostCreatePermissionGroup",
            Summary = "Create a permission group",
            Description = "Creates a group and its module permissions in one transaction. The group needs at least one permission. Each item in `Permissions` has the module `Id` and a `Values` list of permission ids.\n" +
                          "\n" +
                          "**Access:** Admin, or an Employee with the `Permissions.Create` permission.\n" +
                          "\n" +
                          "**Errors:**\n" +
                          "- 400: no permissions sent, or invalid data.\n" +
                          "- 201: group created.\n" +
                          "\n" +
                          "Errors are plain text.",
            Tags = new[] { "5. Staff, Groups & Dashboard" }
        )]
        [SwaggerRequestExample(typeof(CreateGroupDTO), typeof(CreateGroupRequestExample))]
        [SwaggerResponseExample(StatusCodes.Status201Created, typeof(GroupCreateSuccessExample))]
        [SwaggerResponseExample(StatusCodes.Status400BadRequest, typeof(GroupCreateErrorExample))]
        [SwaggerResponseExample(StatusCodes.Status500InternalServerError, typeof(GroupByIdErrorExample))]
        [ProducesResponseType(typeof(string), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(string), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(string), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> CreateGroup([FromBody] CreateGroupDTO groupDTO)
        {
            try
            {
                if (!ModelState.IsValid)
                    return BadRequest("Invalid group data provided.");

                var result = await _unitOfWork.GroupService.CreateGroupAsync(groupDTO);

                if (!result.IsSuccess)
                    return BadRequest(result.Message);

                return StatusCode(201, result.Message);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error creating group: {ex.Message}");
            }
        }

        #endregion

        #region Update Group
        [HttpPut]
        [Route("~/Group/Update/{id}")]
        [Authorize(Policy =
            $"Permission={Permissions.Edit};" +
            $"RequiredRole={Roles.Employee};" +
            $"AllowedRole={Roles.Admin}")]
        [SwaggerOperation(
            OperationId = "PutUpdatePermissionGroup",
            Summary = "Update a permission group",
            Description = "Updates a group. `Name` changes only if you send a non-empty value. If you send `Permissions`, all old module links of the group are deleted and the new ones are saved. This runs in one transaction.\n" +
                          "\n" +
                          "The change applies to every employee in the group. They may need to log in again.\n" +
                          "\n" +
                          "**Access:** Admin, or an Employee with the `Permissions.Edit` permission.\n" +
                          "\n" +
                          "**Errors:**\n" +
                          "- 400: group not found or invalid data.\n" +
                          "\n" +
                          "Errors are plain text.",
            Tags = new[] { "5. Staff, Groups & Dashboard" }
        )]
        [SwaggerRequestExample(typeof(UpdateGroupDTO), typeof(UpdateGroupRequestExample))]
        [SwaggerResponseExample(StatusCodes.Status200OK, typeof(GroupUpdateSuccessExample))]
        [SwaggerResponseExample(StatusCodes.Status400BadRequest, typeof(GroupUpdateErrorExample))]
        [SwaggerResponseExample(StatusCodes.Status500InternalServerError, typeof(GroupByIdErrorExample))]
        [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(string), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(string), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> UpdateGroup(int id, [FromBody] UpdateGroupDTO groupDTO)
        {
            try
            {
                if (!ModelState.IsValid)
                    return BadRequest("Invalid group data provided.");

                var result = await _unitOfWork.GroupService.UpdateGroupAsync(id, groupDTO);

                if (!result.IsSuccess)
                    return BadRequest(result.Message);

                return Ok(result.Message);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error updating group: {ex.Message}");
            }
        }
        #endregion

        #region Delete Group
        [HttpDelete]
        [Route("~/Group/Delete/{id}")]
        [Authorize(Policy =
            $"Permission={Permissions.Delete};" +
            $"RequiredRole={Roles.Employee};" +
            $"AllowedRole={Roles.Admin}")]
        [SwaggerOperation(
            OperationId = "DeletePermissionGroup",
            Summary = "Delete a permission group",
            Description = "Deletes the group and its module links. This is a real delete. A group that still has employees cannot be deleted. Move those employees to another group first.\n" +
                          "\n" +
                          "**Access:** Admin, or an Employee with the `Permissions.Delete` permission.\n" +
                          "\n" +
                          "**Errors:**\n" +
                          "- 400: the group still has employees, or it does not exist.\n" +
                          "- 204: group deleted.\n" +
                          "\n" +
                          "Errors are plain text.",
            Tags = new[] { "5. Staff, Groups & Dashboard" }
        )]
        [SwaggerResponseExample(StatusCodes.Status204NoContent, typeof(GroupDeleteSuccessExample))]
        [SwaggerResponseExample(StatusCodes.Status400BadRequest, typeof(GroupDeleteDependencyErrorExample))]
        [SwaggerResponseExample(StatusCodes.Status500InternalServerError, typeof(GroupByIdErrorExample))]
        [ProducesResponseType(typeof(string), StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(string), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(string), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> DeleteGroup(int id)
        {
            try
            {
                var result = await _unitOfWork.GroupService.DeleteGroupAsync(id);

                if (!result.IsSuccess)
                    return BadRequest(result.Message);

                return StatusCode(204, result.Message);
            }
            catch (Exception ex)
            {
                return BadRequest($"Error deleting group: {ex.Message}");
            }
        }
        #endregion
    }
}
