using Application.Features.Department.Commands;
using Application.Interfaces;
using MediatR;

namespace Application.Features.Department.Handler
{
    public class DeleteDepartmentCommandHandler:IRequestHandler<DeleteDepartmentCommand,int>
    {
        private readonly IDepartment _department;

        public DeleteDepartmentCommandHandler(IDepartment department)
        {
            _department = department;
        }

        public async Task<int> Handle(DeleteDepartmentCommand request, CancellationToken cancellationToken)
        {
            if (request.Id <= 0)
                throw new ArgumentException("Invalid department id");

            var result = await _department.Delete(request.Id);

            if (result == 0)
                throw new KeyNotFoundException("Department not found");

            return result;
        }
    }
}
