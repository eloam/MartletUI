# Sample app run

The sample app ([samples/TodoDemo](../../samples/TodoDemo)) in a real window of the platform (Win32 on Windows, Cocoa
on macOS, X11 on Linux), driven from a background thread. The tests of `tests/MartletUI.Tests` open windows without a
screen (Avalonia.Headless); this program checks what they cannot: the host of each platform, its threads (the
single-threaded apartment of Windows), its rendering, and the memory of a whole application.

It calls the entry point of the sample, with the configuration of the sample, then:

1. waits for the window, saves an image of it (`sample-app-<platform>.png`) and checks that its content is drawn;
2. on Windows, checks that the user interface runs on a single-threaded apartment (STA) thread;
3. clicks the **+** button of the counter 100 times, then 10,000 times three times, and checks after each series that
   the counter shows the number of clicks;
4. measures the managed heap (after a full collection) and the working set of the process after the start and after
   each series, and fails if the managed heap grows by more than 32 bytes per update over the median of the three long
   series: each update would leak memory;
5. adds 1,000 tasks through the field and the **Add** button, scrolls the window through the task list page by page,
   down then up, once then fifteen times, and checks that the list builds only the rows in view (at most 50) and shows
   the last task at the end; it fails if the managed heap grows by more than 1,024 bytes per page over the fifteen
   passes: the rows that scroll away would not be released;
6. writes the measurements to `sample-app-<platform>.md` (and to the summary of the job on GitHub Actions), then closes
   the app.

It exits with 0 if every check passed, 1 otherwise. It needs a screen, so it does not run with `dotnet test`:
continuous integration runs it on Windows, macOS and Linux, after the tests ([ci.yml](../../.github/workflows/ci.yml)),
and uploads the image and the measurements (artifact `sample-app-<os>`).

## Run it locally

The window opens for about thirty seconds, then closes; the clicks, the typing and the scrolling are events raised in
the window, not the mouse or the keyboard.

```bash
dotnet run --project tests/MartletUI.Smoke -- <output folder>
```

On Linux without a screen, run it on a virtual X server:

```bash
xvfb-run -a dotnet run --project tests/MartletUI.Smoke -- <output folder>
```

## Measurements

On macOS (Apple silicon), .NET 10, December 2026, three runs:

| Moment | Managed heap | Working set |
|---|---|---|
| After the start | 5.9 MiB | 181 to 186 MiB |
| After 100 updates | 6.0 MiB | 184 to 191 MiB |
| After 10,100 updates | 6.0 MiB | 190 to 203 MiB |

The managed heap grows by 1 to 5 bytes per update, the noise of the measurement: a leak of 64 bytes per evaluation of
a scope, injected to check the program, gives 163 bytes per update and fails the run. The working set changes by up to
15 MiB from one run to the next, whatever the number of updates (+9.4 MiB after 1,000 updates, −0.2 MiB after 5,000,
+14.6 MiB after 20,000): it holds the caches of Skia and of the fonts, and the memory that the garbage collector keeps
for its next allocations. The summary of each run of continuous integration gives the numbers of Windows and Linux.

The median of three series is checked because, rarely, memory allocated once, or held for a while then freed, falls in
one of them: 510 KiB in a run on macOS, or 51 bytes per update, for code that leaks nothing. A leak makes each series
grow.

The task list (Debug build, four runs): adding a task takes 1.3 to 1.4 ms, and the list builds 14 rows for 1,003 tasks;
a page of scrolling takes 4.6 to 5.4 ms (worst 15 to 20 ms), with at most 26 rows built. The managed heap grows by 100
to 500 bytes per page over 400 pages; a leak of 64 bytes per row built, injected to check the program, gives 4,200 to
4,600 bytes per page and fails the run. Measured right after scrolling, without waiting for the rendering to settle, the
heap still holds up to 10 MiB that the rendering of the last pages releases within a second.
