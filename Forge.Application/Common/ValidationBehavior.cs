using System.Reflection;
using FluentValidation;
using MediatR;

namespace Forge.Application.Common
{
    /// <summary>
    /// Pipeline behavior uruchamiające FluentValidation dla:
    ///  1) samej komendy / requestu,
    ///  2) każdego zagnieżdżonego property (np. CreateUserCommand.Dto, LoginCommand.Request),
    ///     o ile w kontenerze DI jest zarejestrowany IValidator&lt;T&gt; dla jego typu runtime.
    ///
    /// Gdy są błędy:
    ///  - dla TResponse = OperationResult&lt;T&gt; zwraca OperationResult&lt;T&gt;.ValidationFailed(...)
    ///    (zachowuje istniejący wzorzec komunikacji błędów do frontu),
    ///  - dla pozostałych typów rzuca ValidationException jako fallback.
    /// </summary>
    public sealed class ValidationBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
        where TRequest : notnull
    {
        private readonly IEnumerable<IValidator<TRequest>> _validators;
        private readonly IServiceProvider _serviceProvider;

        public ValidationBehavior(
            IEnumerable<IValidator<TRequest>> validators,
            IServiceProvider serviceProvider)
        {
            _validators = validators;
            _serviceProvider = serviceProvider;
        }

        public async Task<TResponse> Handle(
            TRequest request,
            RequestHandlerDelegate<TResponse> next,
            CancellationToken cancellationToken)
        {
            var failures = new List<FluentValidation.Results.ValidationFailure>();

            // 1) walidatory dla samej komendy
            if (_validators.Any())
            {
                var ctx = new ValidationContext<TRequest>(request);
                foreach (var v in _validators)
                {
                    var result = await v.ValidateAsync(ctx, cancellationToken);
                    failures.AddRange(result.Errors);
                }
            }

            // 2) walidatory dla zagnieżdżonych property (Dto, Request, itp.)
            foreach (var prop in typeof(TRequest).GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                // Pomijamy prymitywy / wartości — walidujemy tylko obiekty.
                if (prop.PropertyType.IsValueType || prop.PropertyType == typeof(string))
                    continue;

                var value = prop.GetValue(request);
                if (value is null) continue;

                await ValidateObject(value, failures, cancellationToken);
            }

            if (failures.Count == 0)
                return await next();

            var errors = failures
                .Select(f => new ValidationError(NormalizeField(f.PropertyName), f.ErrorMessage))
                .ToList();

            if (TryBuildValidationFailed(errors, out TResponse? response))
                return response!;

            throw new ValidationException(failures);
        }

        private async Task ValidateObject(
            object target,
            List<FluentValidation.Results.ValidationFailure> failures,
            CancellationToken ct)
        {
            var validatorIface = typeof(IValidator<>).MakeGenericType(target.GetType());
            var enumerableType = typeof(IEnumerable<>).MakeGenericType(validatorIface);

            if (_serviceProvider.GetService(enumerableType) is not System.Collections.IEnumerable enumerable)
                return;

            var ctxType = typeof(ValidationContext<>).MakeGenericType(target.GetType());
            var ctx = (IValidationContext)Activator.CreateInstance(ctxType, target)!;

            foreach (var v in enumerable)
            {
                // IValidator<T> dziedziczy ValidateAsync(IValidationContext, CancellationToken)
                // z niegenerycznego IValidator — rzutujemy i wołamy bez refleksji.
                var validator = (IValidator)v;
                var result = await validator.ValidateAsync(ctx, ct);
                failures.AddRange(result.Errors);
            }
        }

        private static bool TryBuildValidationFailed(
            IReadOnlyList<ValidationError> errors,
            out TResponse? response)
        {
            response = default;
            var responseType = typeof(TResponse);
            if (!responseType.IsGenericType ||
                responseType.GetGenericTypeDefinition() != typeof(OperationResult<>))
            {
                return false;
            }

            var method = responseType.GetMethod(
                nameof(OperationResult<object>.ValidationFailed),
                BindingFlags.Public | BindingFlags.Static);

            response = (TResponse?)method!.Invoke(null, new object[] { errors });
            return true;
        }

        // FluentValidation zwraca pełną ścieżkę ("Dto.Name") — front oczekuje
        // pojedynczego pola w camelCase ("name"), bo nie zna struktury komendy.
        private static string NormalizeField(string field)
        {
            if (string.IsNullOrEmpty(field)) return field;
            var last = field.Split('.').Last();
            return char.ToLowerInvariant(last[0]) + last[1..];
        }
    }
}
