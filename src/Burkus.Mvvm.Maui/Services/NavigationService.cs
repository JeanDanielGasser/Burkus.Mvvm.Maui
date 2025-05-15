namespace Burkus.Mvvm.Maui;

internal class NavigationService : INavigationService
{
    #region Core navigation methods

    public async Task Push<T>() where T : class
    {
        await Push<T>(new NavigationParameters());
    }

    public async Task Push<T>(NavigationParameters navigationParameters) where T : class
    {
        await HandleNavigation(async () =>
            {
                var pageToNavigateTo = ServiceResolver.ResolvePage<T>();

                if (navigationParameters.UseModalNavigation)
                {
                    await Application.Current.MainPage.Navigation.PushModalAsync(pageToNavigateTo, navigationParameters.UseAnimatedNavigation);
                }
                else
                {
                    await Application.Current.MainPage.Navigation.PushAsync(pageToNavigateTo, navigationParameters.UseAnimatedNavigation);
                }
            },
            navigationParameters);
    }

    public async Task Pop()
    {
        await Pop(new NavigationParameters());
    }

    public async Task Pop(NavigationParameters navigationParameters)
    {
        await HandleNavigation(async () =>
            {
                if (navigationParameters.UseModalNavigation)
                {
                    _ = await Application.Current.MainPage.Navigation.PopModalAsync(navigationParameters.UseAnimatedNavigation);
                }
                else
                {
                    _ = await Application.Current.MainPage.Navigation.PopAsync(navigationParameters.UseAnimatedNavigation);
                }
            },
            navigationParameters);
    }

    public async Task PopToRoot()
    {
        await PopToRoot(new NavigationParameters());
    }

    public async Task PopToRoot(NavigationParameters navigationParameters)
    {
        await HandleNavigation(async () =>
            {
                await Application.Current.MainPage.Navigation.PopToRootAsync(navigationParameters.UseAnimatedNavigation);
            },
            navigationParameters);
    }

    #endregion Core navigation methods

    #region Advanced navigation methods

    public async Task GoBack()
    {
        await GoBack(new NavigationParameters());
    }

    public async Task GoBack(NavigationParameters navigationParameters)
    {
        await HandleNavigation(async () =>
            {
                if (navigationParameters.UseModalNavigation)
                {
                    _ = await Application.Current.MainPage.Navigation.PopModalAsync(navigationParameters.UseAnimatedNavigation);
                }
                else
                {
                    if (Application.Current.MainPage.Navigation.NavigationStack.Count <= 1)
                    {
                        // quit the app as this page is the last one
                        Application.Current.Quit();
                    }
                    else
                    {
                        _ = await Application.Current.MainPage.Navigation.PopAsync(navigationParameters.UseAnimatedNavigation);
                    }
                }
            },
            navigationParameters);
    }

    public async Task ReplaceTopPage<T>()
        where T : class
    {
        await ReplaceTopPage<T>(new NavigationParameters());
    }

    public async Task ReplaceTopPage<T>(NavigationParameters navigationParameters)
        where T : class
    {
        await HandleNavigation(async () =>
            {
                var navigation = Application.Current.MainPage.Navigation;
                var pageToNavigateTo = ServiceResolver.ResolvePage<T>();

                navigation.InsertPageBefore(pageToNavigateTo, navigation.NavigationStack.Last());
                await navigation.PopAsync(navigationParameters.UseAnimatedNavigation);
            },
            navigationParameters);
    }

    public async Task ResetStackAndPush<T>()
        where T : class
    {
        await ResetStackAndPush<T>(new NavigationParameters());
    }

    public async Task ResetStackAndPush<T>(NavigationParameters navigationParameters)
        where T : class
    {
        await HandleNavigation(async () =>
            {
                var navigation = Application.Current.MainPage.Navigation;
                var pageToNavigateTo = ServiceResolver.ResolvePage<T>();

                if (navigation.NavigationStack.Count > 0)
                {
                    // insert page as the new root page
                    navigation.InsertPageBefore(pageToNavigateTo, navigation.NavigationStack.Last());
                }
                else
                {
                    // the stack was already empty
                    await navigation.PushAsync(pageToNavigateTo, navigationParameters.UseAnimatedNavigation);
                }

                await navigation.PopToRootAsync(navigationParameters.UseAnimatedNavigation);
            },
            navigationParameters);
    }

    #endregion Advanced navigation methods

    #region URI navigation methods

    public async Task Navigate(string uri)
    {
        await Navigate(uri, new NavigationParameters());
    }

    public async Task Navigate(string uri, NavigationParameters navigationParameters)
    {
        // todo: how to consider modal navigation/animations/parameters etc. at each segment of the navigation
        // todo: need to consider what query parameter should and shouldn't be.
        // should they be only for passing simple variables (strings, bools etc.) rather than complex json objects
        var navigation = Application.Current.MainPage.Navigation;

        var segments = UriUtility.GetUriSegments(uri);
        var instructions = segments.Select(UriUtility.ParseUriSegment)
            .ToList();

        var pagesToRemove = new List<Page>();

        if (UriUtility.IsUriAbsolute(uri))
        {
            if (instructions.Any(instruction => instruction.PageType == typeof(GoBackUriSegment)))
            {
                throw new BurkusMvvmException("You can't perform 'go back' actions during absolute URI navigation");
            }

            // add every page as a page to be removed
            pagesToRemove.AddRange(navigation.NavigationStack);

            foreach (var page in navigation.NavigationStack)
            {
                await LifecycleEventUtility.TriggerOnNavigatingFrom(MauiPageUtility.GetPageBindingContexts(page), navigationParameters);
            }
        }

        if (instructions.Count > 1)
        {
            // handle all but the last instruction
            for (int i = 0; i < instructions.Count() - 1; i++)
            {
                if (instructions[i].PageType == typeof(GoBackUriSegment))
                {
                    // handle "Go Back" URI segments
                    var pageToRemove = navigation.NavigationStack[^(i + 1)];
                    pagesToRemove.Add(pageToRemove);

                    await LifecycleEventUtility.TriggerOnNavigatingFrom(
                        MauiPageUtility.GetPageBindingContexts(pageToRemove),
                        instructions[i].QueryParameters.MergeNavigationParameters(navigationParameters));
                }
                else
                {
                    // push pages relatively onto the stack
                    var pageToNavigateTo = ServiceResolver.Resolve(instructions[i].PageType) as Page;
                    var pushNavigationParameters = instructions[i].QueryParameters.MergeNavigationParameters(navigationParameters);

                    if (pushNavigationParameters.UseModalNavigation)
                    {
                        await Application.Current.MainPage.Navigation.PushModalAsync(pageToNavigateTo, navigationParameters.UseAnimatedNavigation);
                    }
                    else
                    {
                        await Application.Current.MainPage.Navigation.PushAsync(pageToNavigateTo, navigationParameters.UseAnimatedNavigation);
                    }

                    await LifecycleEventUtility.TriggerOnNavigatedTo(
                        MauiPageUtility.GetPageBindingContexts(pageToNavigateTo),
                        pushNavigationParameters);
                }
            }
        }

        // handle final instruction
        var lastInstruction = instructions.Last();

        if (lastInstruction.PageType == typeof(GoBackUriSegment))
        {
            // remove all the pages that needed removed
            foreach (var pageToRemove in pagesToRemove)
            {
                navigation.RemovePage(pageToRemove);
                await LifecycleEventUtility.TriggerOnNavigatedFrom(
                    MauiPageUtility.GetPageBindingContexts(pageToRemove),
                    lastInstruction.QueryParameters.MergeNavigationParameters(navigationParameters));
            }

            var pageToPop = navigation.NavigationStack.Last();
            var popNavigationParameters = lastInstruction.QueryParameters.MergeNavigationParameters(navigationParameters);

            // pop final page
            if (popNavigationParameters.UseModalNavigation)
            {
                _ = await Application.Current.MainPage.Navigation.PopModalAsync(navigationParameters.UseAnimatedNavigation);
            }
            else
            {
                _ = await Application.Current.MainPage.Navigation.PopAsync(navigationParameters.UseAnimatedNavigation);
            }

            await LifecycleEventUtility.TriggerOnNavigatedFrom(
                MauiPageUtility.GetPageBindingContexts(pageToPop),
                popNavigationParameters);
        }
        else
        {
            // push page relatively onto the stack
            var pageToNavigateTo = ServiceResolver.Resolve(lastInstruction.PageType) as Page;
            var pushNavigationParameters = lastInstruction.QueryParameters.MergeNavigationParameters(navigationParameters);

            if (pushNavigationParameters.UseModalNavigation)
            {
                await Application.Current.MainPage.Navigation.PushModalAsync(pageToNavigateTo, navigationParameters.UseAnimatedNavigation);
            }
            else
            {
                await Application.Current.MainPage.Navigation.PushAsync(pageToNavigateTo, navigationParameters.UseAnimatedNavigation);
            }

            // remove all the pages that needed removed
            foreach (var pageToRemove in pagesToRemove)
            {
                navigation.RemovePage(pageToRemove);
                await LifecycleEventUtility.TriggerOnNavigatedFrom(
                    MauiPageUtility.GetPageBindingContexts(pageToRemove),
                    pushNavigationParameters);
            }
        }

        var lastNavigationParameters = lastInstruction.QueryParameters.MergeNavigationParameters(navigationParameters);

        var l_arobjToBindingContexts = MauiPageUtility.GetTopPageBindingContexts();
        
        await LifecycleEventUtility.TriggerOnNavigatedTo(l_arobjToBindingContexts, lastNavigationParameters);

        // if the SelectTab parameter is used, we will switch tab
        SelectTabFromParameters(lastNavigationParameters);
    }

    #endregion URI navigation methods

    #region Internal implementation

    private async Task HandleNavigation(Func<Task> navigationAction, NavigationParameters navigationParameters)
    {
        var l_arobjFromBindingContext = MauiPageUtility.GetTopPageBindingContexts();

        await LifecycleEventUtility.TriggerOnNavigatingFrom(l_arobjFromBindingContext, navigationParameters);

        await navigationAction.Invoke();

        await LifecycleEventUtility.TriggerOnNavigatedFrom(l_arobjFromBindingContext, navigationParameters);

        var l_arobjToBindingContext = MauiPageUtility.GetTopPageBindingContexts();
        await LifecycleEventUtility.TriggerOnNavigatedTo(l_arobjToBindingContext, navigationParameters);

        // if the SelectTab parameter is used, we will switch tab
        SelectTabFromParameters(navigationParameters);
    }

    private void SelectTabFromParameters(NavigationParameters navigationParameters)
    {
        if (string.IsNullOrWhiteSpace(navigationParameters.SelectTab))
        {
            // no tab to select
            return;
        }

        var tabType = UriUtility.FindPageType(navigationParameters.SelectTab);
        SelectTabWithType(tabType);
    }

    /// <summary>
    /// This method allows the <see cref="SelectTab{T}()"/> to be called with reflection.
    /// </summary>
    private async void SelectTabWithType(Type tabType)
    {
        var selectTabMethod = GetType()
            .GetMethod(nameof(SelectTab))
            .MakeGenericMethod(tabType);
        selectTabMethod.Invoke(this, null);
    }

    /// <summary>
    /// This method searches for and tries to find a TabbedPage that is visible to the user.
    /// </summary>
    /// <param name="page">Page to search for a TabbedPage in</param>
    /// <returns>A tabbeed page if found</returns>
    private TabbedPage FindVisibleTabbedPage(Page page)
    {
        return page switch
        {
            TabbedPage tabbedPage => tabbedPage,
            FlyoutPage { Detail: TabbedPage flyoutTabbedPage } => flyoutTabbedPage,
            FlyoutPage { Detail: var detail } => GetTabbedPageFromNavigationPage(detail),
            _ => GetTabbedPageFromNavigationPage(page)
        };
    }

    private TabbedPage GetTabbedPageFromNavigationPage(Page page)
    {
        if (page is NavigationPage { CurrentPage: TabbedPage tabbedPage })
        {
            return tabbedPage;
        }

        return null;
    }

    #endregion Internal implementation

    #region Tab navigation methods

    public void SelectTab<T>() where T : class
    {
        var topPage = MauiPageUtility.GetTopPage();
        var tabbedPage = FindVisibleTabbedPage(topPage);

        if (tabbedPage == null)
        {
            // todo: warn about this in https://github.com/BurkusCat/Burkus.Mvvm.Maui/issues/17 ?
            return;
        }

        foreach (var childPage in tabbedPage.Children)
        {
            var l_pCurrent = childPage is NavigationPage l_npPage ? l_npPage.CurrentPage : childPage;

            if ((l_pCurrent.GetType() == typeof(T)) || typeof(T).IsAssignableTo(l_pCurrent?.BindingContext?.GetType()))
            {
                tabbedPage.CurrentPage = l_pCurrent;
                return;
            }
        }
    }

    #endregion Tab navigation methods

    #region Flyout navigation methods

    public void SwitchFlyoutDetail(Type detailPage)
    {
        var switchFlyoutDetailMethod = GetType()
            .GetMethods()
            .First(methodInfo => methodInfo.Name == nameof(SwitchFlyoutDetail) && methodInfo.IsGenericMethod)
            .MakeGenericMethod(detailPage);
        switchFlyoutDetailMethod.Invoke(this, null);
    }

    public void SwitchFlyoutDetail<T>()
        where T : class
    {
        var flyoutPage = MauiPageUtility.GetTopPage() as FlyoutPage;

        if (flyoutPage == null)
        {
            // todo: warn about this in https://github.com/BurkusCat/Burkus.Mvvm.Maui/issues/17 ?
            return;
        }

        var pageToNavigateTo = ServiceResolver.ResolvePage<T>();

        // wrap the detail in a NavigationPage
        flyoutPage.Detail = new NavigationPage(pageToNavigateTo);

        // close the flyout
        flyoutPage.IsPresented = false;
    }

    // TODO: push to flyout, push to tab, push to navigation page?
    // push to navigation page might be the most versatile since it would allow you to add to tabs, add to flyouts
    // then if you wanted to push above a tabbedpage you would use the normal push
    // a parameter? ToNavigationPage could be used so it could be used with URL navigation or the existing methods

    #endregion Flyout navigation methods
}
