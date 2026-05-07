namespace DialogueSystem.Editor
{
    public class DeleteGroupCommand : GraphCommand
    {
        private DialogueGroup _group;
        public DeleteGroupCommand(DialogueGraphView graphView, DialogueGroup group) : base(graphView)
        { _group = group; }

        public override void Execute()
        {
            if (_group != null && _group.parent != null)
            {
                graphView.RemoveElement(_group);
                graphView.MarkUnsavedChangeWithoutFile();
            }
        }

        public override void Undo()
        {
            if (_group != null)
            {
                graphView.AddElement(_group);
                graphView.MarkUnsavedChangeWithoutFile();
            }
        }
    }
}