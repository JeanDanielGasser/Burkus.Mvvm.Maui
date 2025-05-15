namespace Burkus.Mvvm.Maui;

internal static class LifecycleEventUtility
{
    internal static async Task TriggerOnNavigatingFrom(IEnumerable<object> p_arobjBindingContexts, NavigationParameters navigationParameters)
    {
        foreach(var l_objCurrent in p_arobjBindingContexts)
        {
            if (l_objCurrent is INavigatingEvents l_neNavigatingViewModel)
            {
                await l_neNavigatingViewModel.OnNavigatingFrom(navigationParameters);
            }
        }
    }

    internal static async Task TriggerOnNavigatedFrom(IEnumerable<object> p_arobjBindingContexts, NavigationParameters navigationParameters)
    {
        foreach (var l_objCurrent in p_arobjBindingContexts)
        {
            if (l_objCurrent is INavigatedEvents l_neNavigatingViewModel)
            {
                await l_neNavigatingViewModel.OnNavigatedFrom(navigationParameters);
            }
        }
    }

    internal static async Task TriggerOnNavigatedTo(IEnumerable<object> p_arobjBindingContexts, NavigationParameters navigationParameters)
    {
        foreach (var l_objCurrent in p_arobjBindingContexts)
        {
            if (l_objCurrent is INavigatedEvents l_neNavigatingViewModel)
            {
                await l_neNavigatingViewModel.OnNavigatedTo(navigationParameters);
            }
        }
    }
}