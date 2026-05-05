namespace Burkus.Mvvm.Maui;

public static class ServiceResolver
{
    private static Dictionary<string, Dictionary<Type, Type>> m_dicViewModelPageLinks = [];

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
            var l_aAssembly = typeof(T).Assembly;
            var l_strAssemblyName = l_aAssembly?.GetName().Name;

            if (string.IsNullOrEmpty(l_strAssemblyName)) 
            {
                throw new InvalidOperationException($"Assembly name for {typeof(T).Name} is null or empty.");
            }

            // Dictionnary has never been initialized : fills it with all the ViewModel/Page links stored at this point
            if (!m_dicViewModelPageLinks.ContainsKey(l_strAssemblyName))
            {
                m_dicViewModelPageLinks.Add(l_strAssemblyName, []);

                foreach (var l_tCurrent in l_aAssembly!.GetTypes())
                {
                    System.Diagnostics.Debug.WriteLine($"Scanning type for {l_tCurrent.Name} ViewModel link …");

                    if (!l_tCurrent.IsAssignableTo(typeof(Page))) continue;

                    System.Diagnostics.Debug.WriteLine($"Looking for ViewModel of page: {l_tCurrent.Name}");

                    var l_pFromProvider = GetServiceProvider().GetService(l_tCurrent) as Page;

                    if(l_pFromProvider?.BindingContext == null) continue;

                    var l_tViewModelType = l_pFromProvider.BindingContext.GetType();

                    System.Diagnostics.Debug.WriteLine($"Add link between ViewModel and Page: {l_tViewModelType.Name} -> {l_tCurrent.Name}");

                    m_dicViewModelPageLinks[l_strAssemblyName].Add(l_tViewModelType, l_tCurrent);
                }
            }

            // Find the ViewModel in the dictionary and return the Page
            if (m_dicViewModelPageLinks[l_strAssemblyName].TryGetValue(typeof(T), out var l_tPage))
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