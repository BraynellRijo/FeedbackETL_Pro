using System.Collections.Concurrent;
using CsvHelper.Configuration;
using FeedbackETL.Core.Interfaces.Helpers;
using FeedbackETL.Infrastructure.Features.Feedbacks.Mapping.FeedbackMaps;
using FeedbackETL.Infrastructure.Features.Models.CSV;

namespace FeedbackETL.Infrastructure.Helpers;

/// <summary>Resuelve instancias de <see cref="ClassMap{T}"/> para cada tipo de fila CSV, eliminando los switch hardcodeados en el lector.</summary>
public sealed class CsvMapperFactory : ICsvMapperFactory
{
    private readonly ConcurrentDictionary<Type, Func<object>> _mapRegistrations = new();

    /// <summary>Registra todos los mapeos CSV conocidos para filas de Product, Customer, DataSource, SocialComment, WebReview y Survey.</summary>
    public CsvMapperFactory()
    {
        Register<CSVProductRow>(() => new ProductMap());
        Register<CSVCustomerRow>(() => new CustomerMap());
        Register<CSVDataSourceRow>(() => new DataSourceMap());
        Register<CSVSocialCommentRow>(() => new SocialCommentMap());
        Register<CSVWebReviewRow>(() => new WebReviewMap());
        Register<CSVSurveyRow>(() => new SurveyMap());
    }

    /// <inheritdoc />
    public object GetMap(Type rowType)
    {
        if (_mapRegistrations.TryGetValue(rowType, out var factory))
        {
            return factory();
        }

        throw new ArgumentException(
            $"No CSV mapping registered for type '{rowType.Name}'. "
            + $"Register it in {nameof(CsvMapperFactory)} or ensure the type is one of: "
            + $"{string.Join(", ", _mapRegistrations.Keys.Select(t => t.Name))}.",
            nameof(rowType));
    }

    /// <summary>Registra una función de fábrica para un tipo de fila CSV dado.</summary>
    private void Register<T>(Func<ClassMap<T>> factory) where T : class
    {
        _mapRegistrations.TryAdd(typeof(T), factory);
    }
}
