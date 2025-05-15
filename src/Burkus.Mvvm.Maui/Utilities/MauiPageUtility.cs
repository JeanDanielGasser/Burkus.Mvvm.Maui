namespace Burkus.Mvvm.Maui;

internal static class MauiPageUtility
{
    internal static Page GetTopPage()
    {
        var navigationStack = Application.Current.MainPage?.Navigation.NavigationStack;

        var modalStack = Application.Current.MainPage?.Navigation.ModalStack;

        if (modalStack != null && modalStack.Any())
        {
            // return a modal as the modals are on top
            return modalStack.Last();
        }

        if (navigationStack != null && navigationStack.Any())
        {

            return navigationStack.Last();
        }

        return null;
    }

    internal static IEnumerable<object> GetTopPageBindingContexts()
    {
        return GetPageBindingContexts(GetTopPage());
    }
    
    public static IEnumerable<object> GetPageBindingContexts(Page? p_pRoot)
    {
        if(p_pRoot == null) { return Enumerable.Empty<object>(); }
        
        return GetNavigationAwareBindingContexts(p_pRoot);
    }
    private static bool HasNavigationAwareBindingContext(BindableObject p_boItem)
    {
        return typeof(INavigatingEvents).IsAssignableFrom(p_boItem.BindingContext?.GetType()) ||
          typeof(INavigatedEvents).IsAssignableFrom(p_boItem.BindingContext?.GetType());
    }
    private static IEnumerable<object> GetNavigationAwareBindingContexts(Element p_eOwner)
    {
        var l_arobjResult = new List<object>();

        if (HasNavigationAwareBindingContext(p_eOwner))
        {
            System.Diagnostics.Debug.WriteLine($"Page {p_eOwner.GetType().Name} linked to ViewModel {p_eOwner.BindingContext.GetType().Name}");

            l_arobjResult.Add(p_eOwner.BindingContext);
        }

        foreach (var l_objCurrent in p_eOwner.GetVisualTreeDescendants())
        {
            if ((l_objCurrent is Element l_pCurrent) && HasNavigationAwareBindingContext(l_pCurrent))
            {
                if(l_arobjResult.Any(X => ReferenceEquals(X, l_pCurrent.BindingContext))) continue;

                System.Diagnostics.Debug.WriteLine($"Element {l_pCurrent.GetType().Name} linked to ViewModel {l_pCurrent.BindingContext.GetType().Name}");

                l_arobjResult.Add(l_pCurrent.BindingContext);
            }
        }

        return l_arobjResult;
    }
}