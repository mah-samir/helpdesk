using FluentValidation;
using Helpdesk.Application.Abstractions.Auth;
using Helpdesk.Application.Abstractions.Data;
using Helpdesk.Application.Abstractions.Messaging;
using Helpdesk.Application.Exceptions;
using Helpdesk.Domain.Categories;
using Microsoft.EntityFrameworkCore;

namespace Helpdesk.Application.Features.Categories;

public sealed record CategoryDto(Guid Id, string Name);

public sealed record ListCategoriesQuery : IRequest<IReadOnlyList<CategoryDto>>;

internal sealed class ListCategoriesHandler(IApplicationDbContext db) : IRequestHandler<ListCategoriesQuery, IReadOnlyList<CategoryDto>>
{
    public async Task<IReadOnlyList<CategoryDto>> Handle(ListCategoriesQuery request, CancellationToken cancellationToken) =>
        await db.Categories.OrderBy(c => c.Name).Select(c => new CategoryDto(c.Id, c.Name)).ToListAsync(cancellationToken);
}

public sealed record CreateCategoryCommand(string Name) : IRequest<CategoryDto>;

internal sealed class CreateCategoryValidator : AbstractValidator<CreateCategoryCommand>
{
    public CreateCategoryValidator() => RuleFor(x => x.Name).NotEmpty().MaximumLength(50);
}

internal sealed class CreateCategoryHandler(IApplicationDbContext db, ICurrentUser currentUser)
    : IRequestHandler<CreateCategoryCommand, CategoryDto>
{
    public async Task<CategoryDto> Handle(CreateCategoryCommand request, CancellationToken cancellationToken)
    {
        var name = request.Name.Trim();
        if (await db.Categories.AnyAsync(c => c.Name == name, cancellationToken))
        {
            throw new ConflictException("category.exists", "A category with this name already exists.");
        }

        var category = Category.Create(currentUser.RequireTenantId(), name);
        db.Categories.Add(category);
        await db.SaveChangesAsync(cancellationToken);
        return new CategoryDto(category.Id, category.Name);
    }
}
