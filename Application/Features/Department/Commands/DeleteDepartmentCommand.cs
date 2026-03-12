using MediatR;

namespace Application.Features.Department.Commands
{
    public sealed record DeleteDepartmentCommand(int Id):IRequest<int>;
    
}
