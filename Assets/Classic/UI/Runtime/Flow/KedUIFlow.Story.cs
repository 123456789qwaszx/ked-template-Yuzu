using Ked.Progression;

namespace Ked.Samples.UI
{
    public sealed partial class KedUIFlow
    {
        private ScenarioDefinition _story;

        private void BeginChapter(string chapter)
        {
            void Begin()
            {
                StopFastForward();
                CloseAllPanels();
                _launcher.StartChapter(chapter);
            }
            if (HasAnyProgress()) _modals.Confirm(ConfirmPanel.Question.NewGame, Begin);
            else Begin();
        }

        private static string ChapterName(ChapterDefinition chapter) =>
            string.IsNullOrWhiteSpace(chapter.DisplayName) ? chapter.ChapterId : chapter.DisplayName;
    }
}
