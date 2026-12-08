using System.ComponentModel;
using System.Globalization;
using System.Linq.Expressions;
using System.Reflection;

namespace Core.Persistence.Dynamic;

/// <summary>
/// <see cref="DynamicQuery"/> tanımını ifade ağaçlarıyla (expression tree) <see cref="IQueryable{T}"/>'ye uygular.
/// Metin birleştirme yapılmaz; alan adları yansıma ile doğrulanır, değerler alan tipine çevrilir.
/// </summary>
public static class DynamicQueryExtensions
{
    private static readonly MethodInfo StringContains = typeof(string).GetMethod(nameof(string.Contains), [typeof(string)])!;
    private static readonly MethodInfo StringStartsWith = typeof(string).GetMethod(nameof(string.StartsWith), [typeof(string)])!;
    private static readonly MethodInfo StringEndsWith = typeof(string).GetMethod(nameof(string.EndsWith), [typeof(string)])!;

    public static IQueryable<T> ToDynamic<T>(this IQueryable<T> query, DynamicQuery dynamicQuery)
    {
        ArgumentNullException.ThrowIfNull(dynamicQuery);

        if (dynamicQuery.Filter is not null)
            query = query.Where(BuildPredicate<T>(dynamicQuery.Filter));

        if (dynamicQuery.Sort.Count > 0)
            query = ApplySort(query, dynamicQuery.Sort);

        return query;
    }

    public static Expression<Func<T, bool>> BuildPredicate<T>(Filter filter)
    {
        var parameter = Expression.Parameter(typeof(T), "e");
        var body = BuildFilter(parameter, filter);
        return Expression.Lambda<Func<T, bool>>(body, parameter);
    }

    private static Expression BuildFilter(ParameterExpression parameter, Filter filter)
    {
        Expression? result = null;

        if (!string.IsNullOrWhiteSpace(filter.Field))
            result = BuildCondition(parameter, filter);

        foreach (var child in filter.Filters)
        {
            var childExpression = BuildFilter(parameter, child);
            result = result is null
                ? childExpression
                : filter.Logic == FilterLogic.Or
                    ? Expression.OrElse(result, childExpression)
                    : Expression.AndAlso(result, childExpression);
        }

        return result ?? throw new ArgumentException("Filtrede alan ya da alt filtre bulunmalıdır.", nameof(filter));
    }

    private static Expression BuildCondition(ParameterExpression parameter, Filter filter)
    {
        var member = BuildMemberAccess(parameter, filter.Field!);
        var memberType = member.Type;

        switch (filter.Operator)
        {
            case FilterOperator.IsNull:
                EnsureNullable(memberType, filter.Field!);
                return Expression.Equal(member, Expression.Constant(null, memberType));
            case FilterOperator.IsNotNull:
                EnsureNullable(memberType, filter.Field!);
                return Expression.NotEqual(member, Expression.Constant(null, memberType));
            case FilterOperator.Contains or FilterOperator.StartsWith or FilterOperator.EndsWith:
                if (memberType != typeof(string))
                    throw new ArgumentException($"'{filter.Field}' metin alanı değil; '{filter.Operator}' kullanılamaz.");
                var method = filter.Operator switch
                {
                    FilterOperator.Contains => StringContains,
                    FilterOperator.StartsWith => StringStartsWith,
                    _ => StringEndsWith,
                };
                var notNull = Expression.NotEqual(member, Expression.Constant(null, typeof(string)));
                var call = Expression.Call(member, method, Expression.Constant(filter.Value ?? string.Empty));
                return Expression.AndAlso(notNull, call);
        }

        var constant = Expression.Constant(ConvertValue(filter.Value, memberType, filter.Field!), memberType);
        return filter.Operator switch
        {
            FilterOperator.Eq => Expression.Equal(member, constant),
            FilterOperator.Neq => Expression.NotEqual(member, constant),
            FilterOperator.Lt => Compare(member, constant, Expression.LessThan),
            FilterOperator.Lte => Compare(member, constant, Expression.LessThanOrEqual),
            FilterOperator.Gt => Compare(member, constant, Expression.GreaterThan),
            FilterOperator.Gte => Compare(member, constant, Expression.GreaterThanOrEqual),
            _ => throw new ArgumentOutOfRangeException(nameof(filter), filter.Operator, "Desteklenmeyen operatör."),
        };
    }

    private static Expression Compare(
        Expression member, Expression constant, Func<Expression, Expression, BinaryExpression> comparison)
    {
        if (member.Type == typeof(string))
        {
            // string.Compare(member, constant) op 0
            var compare = Expression.Call(
                typeof(string).GetMethod(nameof(string.Compare), [typeof(string), typeof(string)])!,
                member,
                constant);
            return comparison(compare, Expression.Constant(0));
        }

        return comparison(member, constant);
    }

    private static IQueryable<T> ApplySort<T>(IQueryable<T> query, IReadOnlyList<Sort> sorts)
    {
        var parameter = Expression.Parameter(typeof(T), "e");
        IOrderedQueryable<T>? ordered = null;

        foreach (var sort in sorts)
        {
            var member = BuildMemberAccess(parameter, sort.Field);
            var keySelector = Expression.Lambda(member, parameter);
            var methodName = (ordered is null, sort.Direction) switch
            {
                (true, SortDirection.Asc) => nameof(Queryable.OrderBy),
                (true, SortDirection.Desc) => nameof(Queryable.OrderByDescending),
                (false, SortDirection.Asc) => nameof(Queryable.ThenBy),
                _ => nameof(Queryable.ThenByDescending),
            };

            var source = ordered is null ? query.Expression : ordered.Expression;
            var call = Expression.Call(
                typeof(Queryable),
                methodName,
                [typeof(T), member.Type],
                source,
                Expression.Quote(keySelector));
            ordered = (IOrderedQueryable<T>)query.Provider.CreateQuery<T>(call);
        }

        return ordered ?? query;
    }

    private static MemberExpression BuildMemberAccess(ParameterExpression parameter, string path)
    {
        Expression current = parameter;
        foreach (var part in path.Split('.'))
        {
            var property = current.Type.GetProperty(
                part, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
            if (property is null || !property.CanRead)
                throw new ArgumentException($"Bilinmeyen alan: '{path}'.", nameof(path));
            current = Expression.Property(current, property);
        }

        return (MemberExpression)current;
    }

    private static void EnsureNullable(Type type, string field)
    {
        if (type.IsValueType && Nullable.GetUnderlyingType(type) is null)
            throw new ArgumentException($"'{field}' boş olamayan bir alan; null kontrolü yapılamaz.");
    }

    private static object? ConvertValue(string? value, Type targetType, string field)
    {
        var underlying = Nullable.GetUnderlyingType(targetType);
        if (value is null)
        {
            if (targetType.IsValueType && underlying is null)
                throw new ArgumentException($"'{field}' alanı için değer gerekli.");
            return null;
        }

        var type = underlying ?? targetType;
        try
        {
            if (type == typeof(string)) return value;
            if (type.IsEnum) return Enum.Parse(type, value, ignoreCase: true);
            if (type == typeof(Guid)) return Guid.Parse(value);
            if (type == typeof(DateOnly)) return DateOnly.Parse(value, CultureInfo.InvariantCulture);
            if (type == typeof(DateTime))
                return DateTime.Parse(value, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal);
            if (type == typeof(bool)) return bool.Parse(value);

            var converter = TypeDescriptor.GetConverter(type);
            return converter.ConvertFromInvariantString(value);
        }
        catch (Exception ex) when (ex is FormatException or ArgumentException or NotSupportedException or OverflowException)
        {
            throw new ArgumentException($"'{field}' alanı için geçersiz değer: '{value}'.", ex);
        }
    }
}
