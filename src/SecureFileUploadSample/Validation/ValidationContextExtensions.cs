using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.DependencyInjection;

namespace CloudyWing.SecureFileUploadSample.Validation;

/// <summary>
/// Provides dependency injection helpers for validation contexts.
/// </summary>
public static class ValidationContextExtensions {
    /// <summary>
    /// Creates a service scope from the validation context service provider.
    /// </summary>
    /// <param name="validationContext">The validation context.</param>
    /// <returns>The created service scope.</returns>
    public static IServiceScope CreateScope(this ValidationContext validationContext) {
        IServiceScopeFactory? scopeFactory = validationContext.GetService(typeof(IServiceScopeFactory))
            as IServiceScopeFactory;

        if (scopeFactory is null) {
            throw new InvalidOperationException("驗證內容無法取得 IServiceScopeFactory。");
        }

        return scopeFactory.CreateScope();
    }
}
