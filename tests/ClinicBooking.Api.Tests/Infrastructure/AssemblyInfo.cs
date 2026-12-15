// Integration tests share one database and reset it between tests. A single collection per
// assembly makes every test class run one after another, so a reset never hits a running test.
[assembly: CollectionBehavior(CollectionBehavior.CollectionPerAssembly)]
