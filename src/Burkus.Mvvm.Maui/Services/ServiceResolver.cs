namespace Burkus.Mvvm.Maui;

public static class ServiceResolver
{
    private static Dictionary<Type, Type>? m_dicViewModelPageLinks = [];

    private static IServiceScope scope;

    internal static void RegisterScope(
        IServiceScope serviceScope)
    {
        scope = serviceScope;
    }

    public static IServiceProvider GetServiceProvider()
    {
        return scope.ServiceProvider;
    }

    /// <summary>
    /// Resolves and retrieves an instance of a specified type from the service provider.
    /// </summary>
    /// <typeparam name="T">The type of the instance to retrieve.</typeparam>
    /// <returns>An instance of the specified type.</returns>
    public static T Resolve<T>() where T : class
    {
        return GetServiceProvider().GetRequiredService<T>();
    }

    /// <summary>
    /// Resolves and retrieves the instance of Page from the service provider.
    /// </summary>
    /// <typeparam name="T">The type of the Page or its ViewModel to retrieve.</typeparam>
    /// <returns>An instance of the specified type.</returns>
    public static Page ResolvePage<T>() where T : class
    {
        // Type of Page : retrun the Page instance
        if (typeof(Page).IsAssignableFrom(typeof(T)))
        {
            return (GetServiceProvider().GetRequiredService<T>() as Page)!;
        }
        else
        {
            // Dictionnary has never been initialized : fills it with all the ViewModel/Page links stored at this point
            if (m_dicViewModelPageLinks == null)
            {
                m_dicViewModelPageLinks = [];

                foreach (var l_tCurrent in typeof(T).Assembly.GetTypes())
                {
                    if (!l_tCurrent.IsAssignableTo(typeof(Page))) continue;

                    var l_pFromProvider = GetServiceProvider().GetService(l_tCurrent) as Page;

                    if(l_pFromProvider?.BindingContext == null) continue;

                    m_dicViewModelPageLinks.Add(l_pFromProvider.BindingContext.GetType(), l_tCurrent);
                }
            }

            // Find the ViewModel in the dictionary and return the Page
            if (m_dicViewModelPageLinks.TryGetValue(typeof(T), out var l_tPage))
            {
                return (GetServiceProvider().GetRequiredService(l_tPage) as Page)!;
            }
        }

        throw new InvalidOperationException($"No Page found with ViewModel of type {typeof(T).Name}.");
    }

    /// <summary>
    /// Resolves and retrieves an instance of a specified type from the service provider.
    /// </summary>
    /// <typeparam name="T">The type of the instance to retrieve.</typeparam>
    /// <returns>An instance of the specified type.</returns>
    public static object Resolve(Type type)
    {
        return GetServiceProvider().GetRequiredService(type);
    }
}