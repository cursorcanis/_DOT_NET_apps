using RecipeBox.Web.Recipes;

namespace RecipeBox.Web.Domain;

// C# 15 union types. A method that returns SaveOutcome can only ever produce one of the
// listed cases, and a `switch` over it is exhaustive without a discard arm: add a case here
// and every consumer that forgets to handle it fails to compile.

public sealed record Saved(RecipeDto Recipe);
public sealed record Deleted(int Id);
public sealed record RecipeNotFound(int Id);
public sealed record DuplicateTitle(string Title);
public sealed record NotOwner(int Id);

public union SaveOutcome(Saved, RecipeNotFound, DuplicateTitle, NotOwner);

public union DeleteOutcome(Deleted, RecipeNotFound, NotOwner);
