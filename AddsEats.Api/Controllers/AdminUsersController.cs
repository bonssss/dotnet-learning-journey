using AddsEats.Api.Common;
using AddsEats.Api.Constants;
using AddsEats.Api.DTOs;
using AddsEats.Api.Mappers;
using AddsEats.Api.Services.UserServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AddsEats.Api.Controllers;

/// <summary>
/// Administrative user management. Every action requires the Admin role.
/// </summary>
[ApiController]
[Authorize(Roles = Roles.Admin)]
[Route("api/admin/users")]
[Produces("application/json")]
public class AdminUsersController(UserService userService) : ControllerBase
{
    /// <summary>
    /// Returns a paginated, filterable list of users.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(PaginatedResult<UserProfileDTO>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PaginatedResult<UserProfileDTO>>> GetUsers(
        [FromQuery] UserQuery query,
        CancellationToken cancellationToken)
    {
        return Ok(await userService.GetUsersAsync(query, cancellationToken));
    }

    /// <summary>
    /// Returns one user by id.
    /// </summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(UserProfileDTO), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Error), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserProfileDTO>> GetUser(int id, CancellationToken cancellationToken)
    {
        var user = await userService.GetByIdAsync(id, cancellationToken);
        if (user is null)
        {
            return NotFound(new Error("UserNotFound", $"User with ID {id} was not found.", 404));
        }

        return Ok(user.ToUserProfileDTO());
    }

    /// <summary>
    /// Verifies or unverifies a user.
    /// </summary>
    [HttpPut("{id:int}/verification")]
    [ProducesResponseType(typeof(UserProfileDTO), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Error), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserProfileDTO>> SetVerification(
        int id,
        [FromBody] UpdateVerificationDTO request,
        CancellationToken cancellationToken)
    {
        var result = await userService.SetVerificationAsync(id, request.IsVerified, cancellationToken);
        if (!result.IsSuccess)
        {
            return StatusCode(result.Error!.StatusCode, result.Error);
        }

        return Ok(result.Value);
    }

    /// <summary>
    /// Changes a user's role (Customer or Admin).
    /// </summary>
    [HttpPut("{id:int}/role")]
    [ProducesResponseType(typeof(UserProfileDTO), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Error), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(Error), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserProfileDTO>> SetRole(
        int id,
        [FromBody] UpdateRoleDTO request,
        CancellationToken cancellationToken)
    {
        var result = await userService.SetRoleAsync(id, request.Role, cancellationToken);
        if (!result.IsSuccess)
        {
            return StatusCode(result.Error!.StatusCode, result.Error);
        }

        return Ok(result.Value);
    }
}
