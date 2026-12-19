// Lab 20: every test in this project needs Docker + PostgreSQL → the slow tier of the pyramid.
// Fast feedback loop:  dotnet test -- --filter-not-trait "Category=Integration"
[assembly: Trait("Category", "Integration")]
