using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShippingManagementSystem.Application.DTOs.AuthenticationDTOs;
using ShippingManagementSystem.Application.Helper;
using ShippingManagementSystem.Application.UnitOfWork;
using ShippingManagementSystem.Domain.DTOs.AuthenticationDTOs;
using ShippingManagementSystem.Web.Swagger.AuthenticationExamples.Requests;
using ShippingManagementSystem.Web.Swagger.AuthenticationExamples.Responses.Error;
using ShippingManagementSystem.Web.Swagger.AuthenticationExamples.Responses.Success;
using ShippingManagementSystem.Web.Swagger.Schemas;
using Swashbuckle.AspNetCore.Annotations;
using Swashbuckle.AspNetCore.Filters;

namespace ShippingManagementSystem.Web.Controllers
{
    [Route("[controller]")]
    [ApiController]
    //[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]

    public class AccountsController : ControllerBase
    {
        private readonly IUnitOfWork _unitOfWork;

        public AccountsController(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        #region Login

        [HttpPost]
        [Route("~/Account/Login")]
        [SwaggerOperation(
            OperationId = "PerformLogin",
            Summary = "Log in",
            Description = "Log in with an email (or a username) and a password. The API looks the user up by email first, then by username.\n" +
                          "\n" +
                          "The response contains the user's id, name, email, role and the JWT in `token`. For employees it also contains a `permissions` map, for example `{\"Orders\": [\"View\", \"Create\"]}`. The token is valid for 30 days. Send it in later requests as `Authorization: Bearer {token}`.\n" +
                          "\n" +
                          "**Access:** Public. No token needed.\n" +
                          "\n" +
                          "**Errors:**\n" +
                          "- 400: missing fields or wrong credentials.\n" +
                          "- 500: unexpected server error.",
            Tags = new[] { "1. Account & Authentication" }
        )]
        [SwaggerRequestExample(typeof(LoginDTO), typeof(LoginRequestExample))]
        [SwaggerResponseExample(StatusCodes.Status200OK, typeof(LoginSuccessResponseExample))]
        [SwaggerResponseExample(StatusCodes.Status400BadRequest, typeof(LoginBadRequestExample))]
        [SwaggerResponseExample(StatusCodes.Status500InternalServerError, typeof(InternalServerErrorExample))]
        [ProducesResponseType(typeof(AuthenticationResponseDTO), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> Login([FromBody] LoginDTO model)
        {
            try
            {
                if (!ModelState.IsValid)
                    return BadRequest(ModelState);

                var result = await _unitOfWork.AuthenticationService.Login(model);

                if (!result.IsAuthenticated)
                    return BadRequest(result.Message);
                var permissionList = result?.Permissions?.Select(p => new
                {
                    name = p.Key,
                    values = p.Value
                }).ToList();
                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while processing your request", error = ex.Message });
            }
        }

        #endregion

        #region Forget Password

        [HttpPost]
        [Route("~/Account/ForgetPassword")]
        [SwaggerOperation(
            OperationId = "PostForgetPassword",
            Summary = "Request a password reset email",
            Description = "Sends a password reset email to the given address. The email contains a reset token. Use that token with `POST /Account/ResetPassword`.\n" +
                          "\n" +
                          "On success the response is a text message that includes the email address.\n" +
                          "\n" +
                          "**Access:** Public. No token needed.\n" +
                          "\n" +
                          "**Errors:**\n" +
                          "- 400: invalid request body.\n" +
                          "- 404: no account with that email, or the email could not be sent.\n" +
                          "- 500: unexpected server error.",
            Tags = new[] { "1. Account & Authentication" }
        )]
        [SwaggerRequestExample(typeof(ForgetPasswordDTO), typeof(ForgetPasswordRequestExample))]
        [SwaggerResponseExample(StatusCodes.Status200OK, typeof(ForgetPasswordSuccessExample))]
        [SwaggerResponseExample(StatusCodes.Status400BadRequest, typeof(ForgetPasswordBadRequestExample))]
        [SwaggerResponseExample(StatusCodes.Status500InternalServerError, typeof(InternalServerErrorExample))]
        [ProducesResponseType(typeof(SuccessResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> ForgetPassword([FromBody] ForgetPasswordDTO model)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(ModelState);
                }

                var result = await _unitOfWork.AuthenticationService.ForgetPassword(model);

                if (result != "success")
                {
                    return NotFound(result);
                }

                return Ok($"Forget password request completed successfully for email: {model.Email}");
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while processing your request", error = ex.Message });
            }
        }

        #endregion

        #region Reset Password

        [HttpPost]
        [Route("~/Account/ResetPassword")]
        [SwaggerOperation(
            OperationId = "PostResetPassword",
            Summary = "Reset a password with the emailed token",
            Description = "Sets a new password using the token from the reset email. The new password has to meet the password rules of the system.\n" +
                          "\n" +
                          "A successful reset changes the user's security stamp, so old sessions stop being valid. If the token has expired, request a new one with `POST /Account/ForgetPassword`.\n" +
                          "\n" +
                          "**Access:** Public. No token needed.\n" +
                          "\n" +
                          "**Errors:**\n" +
                          "- 400: invalid request body.\n" +
                          "- 404: wrong email, invalid or expired token, or a password that does not meet the rules.\n" +
                          "- 500: unexpected server error.",
            Tags = new[] { "1. Account & Authentication" }
        )]
        [SwaggerRequestExample(typeof(ResetPasswordDTO), typeof(ResetPasswordRequestExample))]
        [SwaggerResponseExample(StatusCodes.Status200OK, typeof(ResetPasswordSuccessExample))]
        [SwaggerResponseExample(StatusCodes.Status400BadRequest, typeof(ResetPasswordBadRequestExample))]
        [SwaggerResponseExample(StatusCodes.Status500InternalServerError, typeof(InternalServerErrorExample))]
        [ProducesResponseType(typeof(SuccessResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordDTO model)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(ModelState);
                }

                var result = await _unitOfWork.AuthenticationService.ResetPassword(model);

                if (result != "Password Reseted Successful")
                    return NotFound(result);

                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while resetting your password", error = ex.Message });
            }
        }

        #endregion

    }
}
