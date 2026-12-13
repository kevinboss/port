namespace port;

public interface IContainerNamePrompt
{
    string GetIdentifierOfContainerFromUser(
        IReadOnlyCollection<Container> containers,
        string command
    );
}
