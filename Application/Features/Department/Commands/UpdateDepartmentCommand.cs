using Application.ModelDto.Request;
using MediatR;

namespace Application.Features.Department.Commands
{
    public sealed record UpdateDepartmentCommand(DepartmentDto DepartmentDto):IRequest<int>;
}
