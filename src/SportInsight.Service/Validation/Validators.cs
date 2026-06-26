using FluentValidation;
using SportInsight.Core.DTOs.Articles;
using SportInsight.Core.DTOs.Auth;
using SportInsight.Core.DTOs.Categories;
using SportInsight.Core.DTOs.Comments;
using SportInsight.Core.DTOs.Tags;

namespace SportInsight.Service.Validation;

public class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public RegisterRequestValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Password).NotEmpty().MinimumLength(6);
        RuleFor(x => x.DisplayName).NotEmpty().MaximumLength(100);
    }
}

public class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Password).NotEmpty();
    }
}

public class CreateArticleRequestValidator : AbstractValidator<CreateArticleRequest>
{
    public CreateArticleRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(300);
        RuleFor(x => x.Summary).MaximumLength(1000);
        RuleFor(x => x.ContentMarkdown).NotEmpty();
        RuleFor(x => x.CategoryId).NotEmpty();
        RuleForEach(x => x.Tags).MaximumLength(100);
    }
}

public class UpdateArticleRequestValidator : AbstractValidator<UpdateArticleRequest>
{
    public UpdateArticleRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(300);
        RuleFor(x => x.Summary).MaximumLength(1000);
        RuleFor(x => x.ContentMarkdown).NotEmpty();
        RuleFor(x => x.CategoryId).NotEmpty();
        RuleForEach(x => x.Tags).MaximumLength(100);
    }
}

public class CreateCategoryRequestValidator : AbstractValidator<CreateCategoryRequest>
{
    public CreateCategoryRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Description).MaximumLength(500);
    }
}

public class CreateTagRequestValidator : AbstractValidator<CreateTagRequest>
{
    public CreateTagRequestValidator() => RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
}

public class CreateCommentRequestValidator : AbstractValidator<CreateCommentRequest>
{
    public CreateCommentRequestValidator() =>
        RuleFor(x => x.Content).NotEmpty().MaximumLength(4000);
}
