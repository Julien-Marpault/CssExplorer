namespace CssExplorer.Navigation;

internal interface INavigationService
{
    void NavigateTo(string filePath, int line, int column);
}
