using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShippingManagementSystem.Application.DTOs.AuthenticationDTOs;
using ShippingManagementSystem.Application.Helper;
using ShippingManagementSystem.Application.UnitOfWork;
using ShippingManagementSystem.Domain.DTOs;
using ShippingManagementSystem.Domain.DTOs.AuthenticationDTOs;
using ShippingManagementSystem.Domain.DTOs.EmployeeDTOs;
using ShippingManagementSystem.Domain.Specifications.CustomSpecification.EmployeeSpecification;
using ShippingManagementSystem.Web.Swagger.AuthenticationExamples.Requests;
using ShippingManagementSystem.Web.Swagger.AuthenticationExamples.Responses.Error;
using ShippingManagementSystem.Web.Swagger.AuthenticationExamples.Responses.Success;
using ShippingManagementSystem.Web.Swagger.EmployeesExamples.Requests;
using ShippingManagementSystem.Web.Swagger.EmployeesExamples.Responses.Error;
using ShippingManagementSystem.Web.Swagger.EmployeesExamples.Responses.Success;
using ShippingManagementSystem.Web.Swagger.Schemas;
using Swashbuckle.AspNetCore.Annotations;
using Swashbuckle.AspNetCore.Filters;

namespace ShippingManagementSystem.Web.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class EmployeesController : ControllerBase
    {
        private readonly IUnitOfWork _unitOfWork;
        public EmployeesController(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        #region Get All Employees
        [HttpGet]
        [Route("~/Employees/GetAll")]
        [Authorize(Policy =
                    $"Permission={Employees.View};" +
                    $"RequiredRole={Roles.Employee};" +
                    $"AllowedRole={Roles.Admin}")]
        [SwaggerOperation(
            OperationId = "GetEmployeesList",
            Summary = "List employees",
            Description = "Returns a paginated list of employees. Each has account details, the assigned branches and `Permission`, which is the name of the employee's group.\n" +
                          "\n" +
                          "`Search` looks in name, email, phone and address. `IsActive` separates active employees from deactivated ones. The maximum `PageSize` is 10.\n" +
                          "\n" +
                          "**Access:** Admin, or an Employee with the `Employees.View` permission.\n" +
                          "\n" +
                          "**Errors:**\n" +
                          "- 400: error while loading. The body is `{ Message }`.\n" +
                          "- 401: missing or invalid token.\n" +
                          "- 403: no permission.",
            Tags = new[] { "5. Staff, Groups & Dashboard" }
        )]
        [SwaggerRequestExample(typeof(EmployeeParams), typeof(EmployeeParamsExample))]
        [SwaggerResponseExample(StatusCodes.Status200OK, typeof(GetAllEmployeesSuccessExample))]
        [SwaggerResponseExample(StatusCodes.Status400BadRequest, typeof(EmployeeErrorResponseExample))]
        [SwaggerResponseExample(StatusCodes.Status500InternalServerError, typeof(EmployeeErrorResponseExample))]
        [ProducesResponseType(typeof(PaginationResponse<EmployeeDTO>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(object), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(object), StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<IReadOnlyList<EmployeeDTO>>> GetAll([FromQuery] EmployeeParams param)
        {
            try
            {
                var result = await _unitOfWork.EmployeeService.GetAllEmployeesAsync(param);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(new { Message = $"An error occurred: {ex.Message}" });
            }
        }

        #endregion

        #region Add Employee

        [HttpPost]
        [Route("~/Employees/Add")]
        [Authorize(Policy =
            $"Permission={Employees.Create};" +
            $"RequiredRole={Roles.Employee};" +
            $"AllowedRole={Roles.Admin}")]
        [SwaggerOperation(
            OperationId = "PostAddEmployee",
            Summary = "Add an employee",
            Description = "Creates an employee. It creates the user with the `Employee` role, links the user to the branches and copies the permissions of the chosen group into the user's claims. `GroupId` and at least one `BranchId` are required.\n" +
                          "\n" +
                          "The email must be unique. A unique username is generated if needed. Everything runs in one transaction.\n" +
                          "\n" +
                          "**Access:** Admin, or an Employee with the `Employees.Create` permission.\n" +
                          "\n" +
                          "**Errors:**\n" +
                          "- 400: missing fields, email already used, or unknown group or branch.\n" +
                          "- 201: employee created.\n" +
                          "\n" +
                          "Response bodies are JSON with a `Message` field.",
            Tags = new[] { "5. Staff, Groups & Dashboard" }
        )]
        [SwaggerRequestExample(typeof(AddEmployeeDTO), typeof(AddEmployeeRequestExample))]
        [SwaggerResponseExample(StatusCodes.Status201Created, typeof(AddEmployeeSuccessExample))]
        [SwaggerResponseExample(StatusCodes.Status400BadRequest, typeof(AddEmployeeLogicErrorExample))]
        [SwaggerResponseExample(StatusCodes.Status500InternalServerError, typeof(EmployeeErrorResponseExample))]
        [ProducesResponseType(typeof(object), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(object), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(object), StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult> Add(AddEmployeeDTO dto)
        {
            try
            {
                if (!ModelState.IsValid)
                    return BadRequest(ModelState);

                var (isSuccess, message) = await _unitOfWork.EmployeeService.AddEmployeeAsync(dto);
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

        #region Update Employee

        [HttpPut]
        [Route("~/Employees/Update")]
        [Authorize(Policy =
            $"Permission={Employees.Edit};" +
            $"RequiredRole={Roles.Employee};" +
            $"AllowedRole={Roles.Admin}")]
        [SwaggerOperation(
            OperationId = "PutUpdateEmployee",
            Summary = "Update an employee",
            Description = "Updates an employee's profile. If `GroupId` changes, the old permission claims are removed and the new group's claims are saved. If `BranchIds` is sent, it replaces the current branch list. Everything runs in one transaction.\n" +
                          "\n" +
                          "The employee has to log in again to get a token with the new permissions.\n" +
                          "\n" +
                          "**Access:** Admin, or an Employee with the `Employees.Edit` permission.\n" +
                          "\n" +
                          "**Errors:**\n" +
                          "- 400: invalid body, or the employee was not found.",
            Tags = new[] { "5. Staff, Groups & Dashboard" }
        )]
        [SwaggerRequestExample(typeof(UpdateEmployeeDTO), typeof(UpdateEmployeeRequestExample))]
        [SwaggerResponseExample(StatusCodes.Status200OK, typeof(UpdateEmployeeSuccessExample))]
        [SwaggerResponseExample(StatusCodes.Status400BadRequest, typeof(UpdateEmployeeErrorExample))]
        [SwaggerResponseExample(StatusCodes.Status500InternalServerError, typeof(EmployeeErrorResponseExample))]
        [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(object), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(object), StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult> Update(UpdateEmployeeDTO dto)
        {
            try
            {
                if (!ModelState.IsValid || string.IsNullOrEmpty(dto.Id))
                    return BadRequest(new { Message = "Invalid employee data." });

                var (isSuccess, message) = await _unitOfWork.EmployeeService.UpdateEmployeeAsync(dto);
                if (!isSuccess)
                    return BadRequest(new { Message = message });

                return Ok(message);
            }
            catch (Exception ex)
            {
                return BadRequest(new { Message = $"An error occurred: {ex.Message}" });
            }
        }

        #endregion

        #region Delete Employee

        [HttpDelete]
        [Route("~/Employees/Delete/{id}")]
        [Authorize(Policy =
            $"Permission={Employees.Delete};" +
            $"RequiredRole={Roles.Employee};" +
            $"AllowedRole={Roles.Admin}")]
        [SwaggerOperation(
            OperationId = "DeleteEmployeeStatus",
            Summary = "Deactivate or restore an employee",
            Description = "Soft delete. The `IsDeleted` flag on the user is flipped, so calling it again restores the employee. Branch links and the group are kept.\n" +
                          "\n" +
                          "The API has no hard delete for employees.\n" +
                          "\n" +
                          "**Access:** Admin, or an Employee with the `Employees.Delete` permission.\n" +
                          "\n" +
                          "**Errors:**\n" +
                          "- 400: invalid id, or the employee was not found.",
            Tags = new[] { "5. Staff, Groups & Dashboard" }
        )]
        [SwaggerResponseExample(StatusCodes.Status200OK, typeof(DeleteEmployeeSuccessExample))]
        [SwaggerResponseExample(StatusCodes.Status400BadRequest, typeof(DeleteEmployeeErrorExample))]
        [SwaggerResponseExample(StatusCodes.Status500InternalServerError, typeof(EmployeeErrorResponseExample))]
        [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(object), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(object), StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult> Delete(string id)
        {
            try
            {
                var (isSuccess, message) = await _unitOfWork.EmployeeService.DeleteEmployeeAsync(id);
                if (!isSuccess)
                    return BadRequest(new { Message = message });

                return Ok(message);
            }
            catch (Exception ex)
            {
                return BadRequest(new { Message = $"An error occurred: {ex.Message}" });
            }
        }

        #endregion

        #region Get Employee By Id

        [HttpGet]
        [Route("~/Employees/GetById/{id}")]
        [Authorize(Policy =
            $"Permission={Employees.View};" +
            $"RequiredRole={Roles.Employee};" +
            $"AllowedRole={Roles.Admin}")]
        [SwaggerOperation(
            OperationId = "GetEmployeeDetails",
            Summary = "Get an employee by id",
            Description = "Returns one employee with account details, assigned branches and `Permission` (the group name). `id` is the user's id (a GUID).\n" +
                          "\n" +
                          "**Access:** Admin, or an Employee with the `Employees.View` permission.\n" +
                          "\n" +
                          "**Errors:**\n" +
                          "- 404: employee not found.",
            Tags = new[] { "5. Staff, Groups & Dashboard" }
        )]
        [SwaggerResponseExample(StatusCodes.Status200OK, typeof(GetEmployeeByIdSuccessExample))]
        [SwaggerResponseExample(StatusCodes.Status404NotFound, typeof(EmployeeNotFoundExample))]
        [SwaggerResponseExample(StatusCodes.Status500InternalServerError, typeof(EmployeeErrorResponseExample))]
        [ProducesResponseType(typeof(EmployeeDTO), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(object), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(object), StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<EmployeeDTO>> GetById(string id)
        {
            try
            {
                var employee = await _unitOfWork.EmployeeService.GetEmployeeByIdAsync(id);

                if (employee == null)
                    return NotFound(new { Message = "Employee not found." });

                return Ok(employee);
            }
            catch (Exception ex)
            {
                return BadRequest(new { Message = $"An error occurred: {ex.Message}" });
            }
        }

        #endregion

        #region Change Password

        [HttpPost]
        [Route("~/Account/ChangePassword")]
        [Authorize(Roles = $"{Roles.Admin},{Roles.Merchant},{Roles.ShippingRepresentative},{Roles.Employee}")]
        [SwaggerOperation(
            OperationId = "PostChangePassword",
            Summary = "Change your password",
            Description = "Changes the password of a logged-in user. The request needs the current password and the new one. The new password must be different from the current one.\n" +
                          "\n" +
                          "After the change the user has to log in with the new password.\n" +
                          "\n" +
                          "**Access:** Any logged-in user (Admin, Merchant, Shipping Representative or Employee).\n" +
                          "\n" +
                          "**Errors:**\n" +
                          "- 400: invalid request body.\n" +
                          "- 404: user not found, wrong current password, or the new password is the same as the old one.\n" +
                          "- 500: unexpected server error.",
            Tags = new[] { "1. Account & Authentication" }
        )]
        [SwaggerRequestExample(typeof(ChangePasswordDTO), typeof(ChangePasswordRequestExample))]
        [SwaggerResponseExample(StatusCodes.Status200OK, typeof(ChangePasswordSuccessExample))]
        [SwaggerResponseExample(StatusCodes.Status400BadRequest, typeof(ChangePasswordBadRequestExample))]
        [SwaggerResponseExample(StatusCodes.Status404NotFound, typeof(ChangePasswordNotFoundExample))]
        [SwaggerResponseExample(StatusCodes.Status500InternalServerError, typeof(InternalServerErrorExample))]
        [ProducesResponseType(typeof(SuccessResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordDTO model)
        {
            try
            {
                if (!ModelState.IsValid)
                    return BadRequest(ModelState);

                var result = await _unitOfWork.AuthenticationService.ChangePassword(model);

                if (result != "Password changed successfully.")
                {
                    return NotFound(result);
                }

                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while changing your password", error = ex.Message });
            }
        }
        #endregion

        #region GetSpecificUserData

        [HttpGet]
        [Route("~/Account/GetSpecificUserData/{role}/{id}")]
        [Authorize(Roles = $"{Roles.Admin},{Roles.Merchant},{Roles.ShippingRepresentative},{Roles.Employee}")]
        [SwaggerOperation(
            OperationId = "GetProfileById",
            Summary = "Get a user's profile by role and id",
            Description = "Returns the profile of one user. `role` decides which profile is loaded: `Employee`, `Merchant` or `ShippingRepresentative`. `id` is the user's id (a GUID).\n" +
                          "\n" +
                          "An employee profile includes a `Permissions` map. A merchant profile includes the merchant's special city prices.\n" +
                          "\n" +
                          "The endpoint does not check that the id belongs to the caller. Any logged-in user can read any profile.\n" +
                          "\n" +
                          "**Access:** Any logged-in user (Admin, Merchant, Shipping Representative or Employee).\n" +
                          "\n" +
                          "**Errors:**\n" +
                          "- 404: user not found.\n" +
                          "- 500: unexpected server error.",
            Tags = new[] { "1. Account & Authentication" }
        )]
        [SwaggerResponseExample(StatusCodes.Status200OK, typeof(GetEmployeeProfileSuccessExample))]
        [SwaggerResponseExample(StatusCodes.Status200OK, typeof(GetMerchantProfileExample))]
        [SwaggerResponseExample(StatusCodes.Status200OK, typeof(GetRepresentativeProfileExample))]
        [SwaggerResponseExample(StatusCodes.Status404NotFound, typeof(UserNotFoundExample))]
        [SwaggerResponseExample(StatusCodes.Status500InternalServerError, typeof(InternalErrorExample))]
        [ProducesResponseType(typeof(SpecificUserDataDTO), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetSpecificUserData(string role, string id)
        {
            try
            {
                var userdata = await _unitOfWork.AuthenticationService.GetSpecificUser(role, id);
                if (userdata == null)
                {
                    return NotFound("User not found");
                }
                return Ok(userdata);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while processing your request", error = ex.Message });
            }
        }

        #endregion

        #region Update User Data

        [HttpPut]
        [Route("~/Account/EditProfile")]
        [Authorize(Roles = $"{Roles.Admin},{Roles.Merchant},{Roles.ShippingRepresentative},{Roles.Employee}")]
        [SwaggerOperation(
            OperationId = "PutEditProfile",
            Summary = "Edit your profile",
            Description = "Updates a user's profile. Only the fields you send with a value are changed. Fields you leave out or send as `null` stay as they are.\n" +
                          "\n" +
                          "Changing the email or username changes what the user logs in with.\n" +
                          "\n" +
                          "**Access:** Any logged-in user (Admin, Merchant, Shipping Representative or Employee).\n" +
                          "\n" +
                          "**Errors:**\n" +
                          "- 400: user not found or the update was rejected (for example, a duplicate email).",
            Tags = new[] { "1. Account & Authentication" }
        )]
        [SwaggerRequestExample(typeof(SpecificUserDataDTO), typeof(EditProfileRequestExample))]
        [SwaggerResponseExample(StatusCodes.Status200OK, typeof(EditProfileSuccessExample))]
        [SwaggerResponseExample(StatusCodes.Status400BadRequest, typeof(EditProfileBadRequestExample))]
        [SwaggerResponseExample(StatusCodes.Status500InternalServerError, typeof(InternalServerErrorExample))]
        [ProducesResponseType(typeof(SuccessResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> UpdateUserData(SpecificUserDataDTO dto)
        {
            try
            {
                if (!ModelState.IsValid || string.IsNullOrEmpty(dto.Id))
                    return BadRequest(new { Message = "Invalid user data." });

                var (isSuccess, message) = await _unitOfWork.AuthenticationService.UpdateUserData(dto);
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
