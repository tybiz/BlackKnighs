using BlackKnights.Api.Models;
using BlackKnights.Application.Models;
using BlackKnights.Domain.Entities;

namespace BlackKnights.Api.Extensions;

public static class ResponseMappings
{
    public static UserResponse ToResponse(this User user)
        => new(user.Username, user.Email);
}
