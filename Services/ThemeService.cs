using Microsoft.JSInterop;

namespace RiyaziyyatLab.Services;

public class ThemeService
{
    private readonly IJSRuntime _js;

    public string Current { get; private set; } = "light";

    public ThemeService(IJSRuntime js)
    {
        _js = js;
    }

    public async Task InitializeAsync()
    {
        Current = await _js.InvokeAsync<string>("themeInterop.get");
    }

    public async Task ToggleAsync()
    {
        Current = await _js.InvokeAsync<string>("themeInterop.toggle");
    }
}