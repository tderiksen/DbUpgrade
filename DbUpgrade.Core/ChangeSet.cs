using DbUpgrade.Core.Changes;
namespace DbUpgrade.Core
{
    public abstract class ChangeSet
    {
        private readonly List<IDatabaseChange> _changes = new List<IDatabaseChange>();
        public abstract string Version { get; }
        protected abstract void Define();

        protected void AddChange(IDatabaseChange change)
        {
            _changes.Add(change);
        }
        protected void AddChanges(List<IDatabaseChange> changes) => _changes.AddRange(changes);

        public IReadOnlyList<IDatabaseChange> Build()
        {
            _changes.Clear();
            Define();
            var duplicate = _changes.GroupBy(c => c.Name).FirstOrDefault(g => g.Count() > 1);
            if (duplicate is not null)
                throw new ChangeDefinitionException($"ChangeSet {Version}: duplicate change '{duplicate.Key}'");
            return _changes;
        }
    }
}