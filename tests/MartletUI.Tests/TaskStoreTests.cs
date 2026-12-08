// Copyright (c) Yohann Breuil.
// Licensed under the MIT License.

using TodoDemo.Tasks;

namespace MartletUI.Tests;

/// <summary>
/// The tasks of the sample application, tested without a window: the store holds them apart from any view.
/// </summary>
public class TaskStoreTests
{
    [Fact]
    public void A_task_is_added_with_its_title_trimmed_and_a_blank_title_adds_nothing()
    {
        var store = new TaskStore();

        Todo? added = store.Add("  Publish the release ");
        Assert.Null(store.Add("   "));

        Assert.Same(store.Todos[^1], added);
        Assert.Equal("Publish the release", added?.Title);
        Assert.Equal(4, store.Todos.Count);
        Assert.Equal(2, store.Left);
    }

    [Fact]
    public void Purge_removes_the_completed_tasks()
    {
        var store = new TaskStore();
        Assert.True(store.HasDone);

        store.Purge();

        Assert.Equal(["Add a mobile backend"], store.Todos.Select(todo => todo.Title));
        Assert.False(store.HasDone);
    }

    [Fact]
    public async Task A_suggestion_is_added_after_thinking()
    {
        var store = new TaskStore();

        Task suggestion = store.SuggestAsync(TestContext.Current.CancellationToken);
        Assert.True(store.Thinking);
        await suggestion;

        Assert.False(store.Thinking);
        Assert.Equal(4, store.Todos.Count);
    }

    [Fact]
    public async Task A_suggestion_stops_when_its_token_is_cancelled()
    {
        var store = new TaskStore();
        using var cancellation = new CancellationTokenSource();

        Task suggestion = store.SuggestAsync(cancellation.Token);
        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => suggestion);
        Assert.False(store.Thinking);
        Assert.Equal(3, store.Todos.Count);
    }
}
