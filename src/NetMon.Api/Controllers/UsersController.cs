using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NetMon.Api.Auth;
using NetMon.Core.Dtos;
using NetMon.Core.Interfaces;

namespace NetMon.Api.Controllers;

/// <summary>Kullanıcı yönetimi: yalnızca Admin.</summary>
[ApiController]
[Route("api/v1/users")]
[Authorize(Roles = Roles.Admin)]
public class UsersController(IUserService users) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<UserDto>>> List(CancellationToken ct) => Ok(await users.ListAsync(ct));

    [HttpPost]
    public async Task<ActionResult<UserDto>> Create(UserCreateDto dto, CancellationToken ct) =>
        Ok(await users.CreateAsync(dto, User.GetUserId(), ct));

    [HttpPut("{id:int}")]
    public async Task<ActionResult<UserDto>> Update(int id, UserUpdateDto dto, CancellationToken ct) =>
        await users.UpdateAsync(id, dto, User.GetUserId(), ct) is { } u ? Ok(u) : NotFound();
}
