using AlertesMobiles.Client.Application;
using Microsoft.Maui.ApplicationModel;

namespace AlertesMobiles.Client.Android;

public sealed class AndroidUiDispatcher : IUiDispatcher
{
    public void Dispatch(Action action) => MainThread.BeginInvokeOnMainThread(action);
}
