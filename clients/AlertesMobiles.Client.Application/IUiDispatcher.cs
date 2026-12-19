namespace AlertesMobiles.Client.Application;

public interface IUiDispatcher
{
    void Dispatch(Action action);
}
