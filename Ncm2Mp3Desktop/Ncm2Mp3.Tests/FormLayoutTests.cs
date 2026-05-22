using System.Reflection;
using System.Windows.Forms;
using Ncm2Mp3.App;

namespace Ncm2Mp3.Tests;

[TestClass]
public sealed class FormLayoutTests
{
    [TestMethod]
    public void FooterAndAdvancedButtons_AreWideEnoughForTheirText()
    {
        RunInSta(() =>
        {
            using var form = new Form1();
            form.Show();
            Application.DoEvents();

            AssertButtonFits(form, "\u6536\u8d77");
            AssertButtonFits(form, "\u6062\u590d\u9ed8\u8ba4");
            AssertButtonFits(form, "\u5e94\u7528\u5e76\u8fd4\u56de");
            AssertButtonFits(form, "\u8f93\u5165\u4e0e\u8f93\u51fa");
            AssertButtonFits(form, "\u683c\u5f0f\u4e0e\u53c2\u6570");
            AssertButtonFits(form, "\u89c4\u5219\u4e0e\u540e\u5904\u7406");
            AssertButtonFits(form, "\u683c\u5f0f\u63d0\u793a");
        });
    }

    [TestMethod]
    public void ClearQueueButton_UsesIconWithAccessibleLabel()
    {
        RunInSta(() =>
        {
            using var form = new Form1();
            form.Show();
            Application.DoEvents();

            var button = FindControls<Button>(form).Single(control => control.Name == "ClearQueueButton");
            Assert.AreEqual("\u6e05\u7a7a\u5217\u8868", button.AccessibleName);
            Assert.AreEqual(ContentAlignment.MiddleCenter, button.TextAlign);
            Assert.AreEqual(48, button.Width);
            Assert.AreEqual(48, button.Height);
        });
    }

    [TestMethod]
    public void AdvancedNavigationButtons_AreCentered()
    {
        RunInSta(() =>
        {
            using var form = new Form1();
            form.Show();
            FindButton(form, "\u9ad8\u7ea7\u8bbe\u7f6e").PerformClick();
            Application.DoEvents();

            foreach (var text in new[]
                     {
                         "\u8f93\u5165\u4e0e\u8f93\u51fa",
                         "\u683c\u5f0f\u4e0e\u53c2\u6570",
                         "\u89c4\u5219\u4e0e\u540e\u5904\u7406",
                         "\u683c\u5f0f\u63d0\u793a"
                     })
            {
                var button = FindButton(form, text);
                Assert.AreEqual(ContentAlignment.MiddleCenter, button.TextAlign, $"Button '{text}' is not centered.");
            }
        });
    }

    [TestMethod]
    public void AdvancedDialogBody_SitsBetweenHeaderAndFooter()
    {
        RunInSta(() =>
        {
            using var form = new Form1();
            form.Show();
            FindButton(form, "\u9ad8\u7ea7\u8bbe\u7f6e").PerformClick();
            Application.DoEvents();

            var dialog = GetPrivateField<Panel>(form, "_dialog");
            var body = GetPrivateField<Panel>(form, "_dialogBody");
            var dialogLayout = dialog.Controls.OfType<TableLayoutPanel>().Single();
            var header = dialogLayout.GetControlFromPosition(0, 0)!;
            var footer = dialogLayout.GetControlFromPosition(0, 2)!;

            Assert.IsGreaterThanOrEqualTo(header.Bottom, body.Top, $"body top={body.Top}, header bottom={header.Bottom}");
            Assert.IsLessThanOrEqualTo(footer.Top, body.Bottom, $"body bottom={body.Bottom}, footer top={footer.Top}");
        });
    }

    [TestMethod]
    public void AdvancedDialogNavigation_LeavesRoomForContent()
    {
        RunInSta(() =>
        {
            using var form = new Form1();
            form.Show();
            FindButton(form, "\u9ad8\u7ea7\u8bbe\u7f6e").PerformClick();
            Application.DoEvents();

            var dialogBody = GetPrivateField<Panel>(form, "_dialogBody");
            var layout = dialogBody.Controls.OfType<TableLayoutPanel>().Single();
            var navWidth = layout.GetColumnWidths()[0];
            var contentWidth = layout.GetColumnWidths()[1];

            Assert.IsGreaterThanOrEqualTo(220, navWidth, $"nav width={navWidth}");
            Assert.IsGreaterThan(navWidth, contentWidth, $"content width={contentWidth}, nav width={navWidth}");
        });
    }

    [TestMethod]
    public void CardContent_StartsBelowCardTitle()
    {
        RunInSta(() =>
        {
            using var form = new Form1();
            form.Show();
            FindButton(form, "\u9ad8\u7ea7\u8bbe\u7f6e").PerformClick();
            Application.DoEvents();

            var cards = new (string Nav, string Title)[]
            {
                ("\u8f93\u5165\u4e0e\u8f93\u51fa", "\u8f93\u5165\u4e0e\u8f93\u51fa"),
                ("\u683c\u5f0f\u4e0e\u53c2\u6570", "\u683c\u5f0f\u4e0e ffmpeg \u53c2\u6570"),
                ("\u89c4\u5219\u4e0e\u540e\u5904\u7406", "\u89c4\u5219\u4e0e\u540e\u5904\u7406"),
                ("\u683c\u5f0f\u63d0\u793a", "\u683c\u5f0f\u63d0\u793a")
            };

            foreach (var (nav, title) in cards)
            {
                FindButton(form, nav).PerformClick();
                Application.DoEvents();

                var titleLabel = FindControls<Label>(form).Single(label => label.Text == title && label.Visible);
                var cardPanel = (Panel)titleLabel.Parent!;
                var contentHost = cardPanel.Tag as Panel;
                Assert.IsNotNull(contentHost, $"Card '{title}' is missing content host.");
                var content = contentHost.Controls.OfType<TableLayoutPanel>().Single();
                var titleBottom = titleLabel.RectangleToScreen(titleLabel.ClientRectangle).Bottom;
                var contentTop = content.RectangleToScreen(content.ClientRectangle).Top;
                Assert.IsGreaterThanOrEqualTo(titleBottom, contentTop, $"Card '{title}' content top={contentTop}, title bottom={titleBottom}");
            }
        });
    }

    private static void AssertButtonFits(Control root, string text)
    {
        var button = FindButton(root, text);
        var preferred = button.GetPreferredSize(Size.Empty);
        Assert.IsGreaterThanOrEqualTo(preferred.Width, button.Width, $"Button '{text}' width {button.Width} is smaller than preferred width {preferred.Width}.");
        Assert.IsGreaterThanOrEqualTo(preferred.Height, button.Height, $"Button '{text}' height {button.Height} is smaller than preferred height {preferred.Height}.");
    }

    private static Button FindButton(Control root, string text) =>
        FindControls<Button>(root).Single(button => button.Text == text);

    private static IEnumerable<T> FindControls<T>(Control root) where T : Control
    {
        foreach (Control child in root.Controls)
        {
            if (child is T match)
            {
                yield return match;
            }

            foreach (var descendant in FindControls<T>(child))
            {
                yield return descendant;
            }
        }
    }

    private static T GetPrivateField<T>(object instance, string fieldName)
    {
        var field = instance.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic);
        Assert.IsNotNull(field, $"Field '{fieldName}' was not found.");
        return (T)field.GetValue(instance)!;
    }

    private static void RunInSta(Action action)
    {
        Exception? failure = null;
        using var completed = new ManualResetEventSlim(false);
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                failure = ex;
            }
            finally
            {
                completed.Set();
            }
        });

        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        completed.Wait();

        if (failure is not null)
        {
            throw new AssertFailedException(failure.ToString());
        }
    }
}
