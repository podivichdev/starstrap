using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;

using Bloxstrap.UI.Elements.About;
using System.Windows;

namespace Bloxstrap.UI.ViewModels.Installer
{
    internal class LaunchMenuViewModel : NotifyPropertyChangedViewModel
    {
        private List<ChangelogEntry> _changelog = new();

        public List<ChangelogEntry> Changelog
        {
            get => _changelog;
            set
            {
                _changelog = value;
                OnPropertyChanged(nameof(Changelog));
            }
        }

        public event EventHandler<NextAction>? CloseWindowRequest;

        public string Version => string.Format(Strings.Menu_About_Version, App.Version);

        public void SetChangelog(string text)
        {
            var entries = new List<ChangelogEntry>();
            ChangelogEntry? current = null;

            foreach (string rawLine in text.Split(new[] { "\r\n", "\n", "\r" }, StringSplitOptions.RemoveEmptyEntries))
            {
                string line = rawLine.Trim();

                if (String.IsNullOrEmpty(line))
                    continue;

                if (line.StartsWith("-") || line.StartsWith("*") || line.StartsWith("•"))
                {
                    if (current is null)
                    {
                        current = new ChangelogEntry { Version = $"v{App.Version}" };
                        entries.Add(current);
                    }

                    string change = line[1..].Trim();

                    if (!String.IsNullOrEmpty(change))
                        current.Changes.Add(change);
                }
                else
                {
                    current = new ChangelogEntry { Version = line.TrimStart('#').Trim() };
                    entries.Add(current);
                }
            }

            Changelog = entries;
        }

        public ICommand LaunchSettingsCommand => new RelayCommand(() => CloseWindowRequest?.Invoke(this, NextAction.LaunchSettings));

        public ICommand LaunchRobloxCommand => new RelayCommand(() => CloseWindowRequest?.Invoke(this, NextAction.LaunchRoblox));

        public ICommand LaunchRobloxStudioCommand => new RelayCommand(() => CloseWindowRequest?.Invoke(this, NextAction.LaunchRobloxStudio));

        public ICommand LaunchAboutCommand => new RelayCommand(() => new MainWindow().ShowDialog());

        public ICommand LaunchGroupCommand => new RelayCommand(() => Utilities.ShellExecute(StaticContent.RobloxGroupURL));

        public ICommand LaunchHelpCommand => new RelayCommand(() => Utilities.ShellExecute(StaticContent.HelpURL));
    }
}
