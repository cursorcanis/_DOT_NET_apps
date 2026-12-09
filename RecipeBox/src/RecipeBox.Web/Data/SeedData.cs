using RecipeBox.Web.Domain;

namespace RecipeBox.Web.Data;

internal static class SeedData
{
    private static Ingredient I(string name, decimal? qty = null, string? unit = null) =>
        new() { Name = name, Quantity = qty, Unit = unit };

    public static List<Recipe> Recipes() =>
    [
        new()
        {
            Title = "Classic Margherita Pizza",
            Summary = "Blistered Neapolitan-style pizza with San Marzano tomato, fresh mozzarella and basil.",
            Cuisine = "Italian", Difficulty = Difficulty.Medium, PrepMinutes = 30, CookMinutes = 10, Servings = 2,
            Ingredients = [I("pizza dough", 500, "g"), I("san marzano tomatoes", 400, "g"), I("fresh mozzarella", 250, "g"), I("basil leaves", 10), I("olive oil", 2, "tbsp"), I("sea salt", 1, "tsp")],
            Steps = ["Preheat the oven and a pizza steel to the maximum temperature for 45 minutes.", "Crush the tomatoes by hand with salt.", "Stretch the dough into two thin rounds.", "Top with tomato and torn mozzarella.", "Bake 6–8 minutes until blistered, finish with basil and olive oil."],
            Tags = ["pizza", "vegetarian", "baking", "tomato"],
        },
        new()
        {
            Title = "Spaghetti Aglio e Olio",
            Summary = "Midnight pasta: garlic gently fried in olive oil with chili flakes and parsley.",
            Cuisine = "Italian", Difficulty = Difficulty.Easy, PrepMinutes = 5, CookMinutes = 12, Servings = 2,
            Ingredients = [I("spaghetti", 200, "g"), I("garlic cloves", 6), I("olive oil", 80, "ml"), I("chili flakes", 1, "tsp"), I("parsley", 1, "handful")],
            Steps = ["Boil the spaghetti in well-salted water.", "Slowly fry sliced garlic in olive oil until golden.", "Add chili flakes, then a ladle of pasta water.", "Toss the pasta in the pan with parsley until glossy."],
            Tags = ["pasta", "vegetarian", "quick", "garlic"],
        },
        new()
        {
            Title = "Creamy Tomato Basil Soup",
            Summary = "Roasted tomatoes and garlic blended with cream and fresh basil.",
            Cuisine = "American", Difficulty = Difficulty.Easy, PrepMinutes = 10, CookMinutes = 40, Servings = 4,
            Ingredients = [I("tomatoes", 1, "kg"), I("garlic cloves", 4), I("onion", 1), I("vegetable stock", 500, "ml"), I("heavy cream", 100, "ml"), I("basil leaves", 15)],
            Steps = ["Roast halved tomatoes, onion and garlic at 200°C for 30 minutes.", "Simmer with stock for 10 minutes.", "Blend with cream and basil until smooth.", "Season and serve with grilled cheese."],
            Tags = ["soup", "vegetarian", "tomato", "comfort"],
        },
        new()
        {
            Title = "Chicken Tikka Masala",
            Summary = "Charred yogurt-marinated chicken in a spiced, creamy tomato sauce.",
            Cuisine = "Indian", Difficulty = Difficulty.Medium, PrepMinutes = 30, CookMinutes = 40, Servings = 4,
            Ingredients = [I("chicken thighs", 800, "g"), I("plain yogurt", 200, "g"), I("garam masala", 2, "tbsp"), I("tomato passata", 400, "g"), I("heavy cream", 150, "ml"), I("ginger", 1, "tbsp"), I("garlic cloves", 4)],
            Steps = ["Marinate chicken in yogurt, garlic, ginger and half the spices for at least 1 hour.", "Grill or broil the chicken until charred.", "Simmer passata with the remaining spices for 15 minutes.", "Stir in cream and the chicken; simmer 10 minutes."],
            Tags = ["curry", "chicken", "spicy", "tomato"],
        },
        new()
        {
            Title = "Chana Masala",
            Summary = "Chickpeas simmered in a tangy onion-tomato gravy with warming spices.",
            Cuisine = "Indian", Difficulty = Difficulty.Easy, PrepMinutes = 10, CookMinutes = 30, Servings = 4,
            Ingredients = [I("chickpeas", 2, "cans"), I("onion", 2), I("tomatoes", 3), I("garam masala", 1, "tbsp"), I("cumin seeds", 1, "tsp"), I("ginger", 1, "tbsp"), I("cilantro", 1, "handful")],
            Steps = ["Fry cumin seeds, then onions until deep golden.", "Add ginger, spices and chopped tomatoes; cook down.", "Add chickpeas and water; simmer 20 minutes.", "Finish with lemon and cilantro."],
            Tags = ["curry", "vegan", "chickpeas", "spicy"],
        },
        new()
        {
            Title = "Beef Tacos al Carbon",
            Summary = "Lime-and-garlic marinated grilled steak in warm corn tortillas with salsa verde.",
            Cuisine = "Mexican", Difficulty = Difficulty.Medium, PrepMinutes = 20, CookMinutes = 15, Servings = 4,
            Ingredients = [I("flank steak", 700, "g"), I("limes", 3), I("garlic cloves", 3), I("corn tortillas", 12), I("onion", 1), I("cilantro", 1, "handful"), I("salsa verde", 200, "ml")],
            Steps = ["Marinate steak with lime juice, garlic and salt for 1 hour.", "Grill over high heat, rest, and slice thinly against the grain.", "Warm tortillas on the grill.", "Serve with onion, cilantro and salsa verde."],
            Tags = ["tacos", "beef", "grill", "spicy"],
        },
        new()
        {
            Title = "Black Bean Quesadillas",
            Summary = "Crispy tortillas stuffed with spiced black beans, corn and melted cheese.",
            Cuisine = "Mexican", Difficulty = Difficulty.Easy, PrepMinutes = 10, CookMinutes = 10, Servings = 2,
            Ingredients = [I("flour tortillas", 4), I("black beans", 1, "can"), I("corn kernels", 150, "g"), I("cheddar cheese", 150, "g"), I("cumin", 1, "tsp"), I("chili powder", 1, "tsp")],
            Steps = ["Mash half the beans with spices.", "Spread on tortillas, add corn and cheese, fold.", "Toast in a dry pan until crisp on both sides."],
            Tags = ["vegetarian", "quick", "cheese", "beans"],
        },
        new()
        {
            Title = "Japanese Chicken Teriyaki",
            Summary = "Pan-seared chicken thighs glazed in a glossy soy-mirin teriyaki sauce.",
            Cuisine = "Japanese", Difficulty = Difficulty.Easy, PrepMinutes = 10, CookMinutes = 15, Servings = 2,
            Ingredients = [I("chicken thighs", 500, "g"), I("soy sauce", 3, "tbsp"), I("mirin", 3, "tbsp"), I("sake", 2, "tbsp"), I("sugar", 1, "tbsp"), I("steamed rice", 2, "cups")],
            Steps = ["Sear chicken skin-side down until crisp.", "Flip, cook through, and pour off excess fat.", "Add soy, mirin, sake and sugar; reduce to a glaze.", "Slice and serve over rice."],
            Tags = ["chicken", "rice", "quick", "glaze"],
        },
        new()
        {
            Title = "Miso Ramen",
            Summary = "Rich miso broth with springy noodles, soft eggs, corn and scallions.",
            Cuisine = "Japanese", Difficulty = Difficulty.Hard, PrepMinutes = 30, CookMinutes = 60, Servings = 4,
            Ingredients = [I("ramen noodles", 4, "portions"), I("white miso", 4, "tbsp"), I("chicken stock", 1.5m, "l"), I("eggs", 4), I("corn kernels", 150, "g"), I("scallions", 4), I("sesame oil", 1, "tbsp")],
            Steps = ["Soft-boil eggs for 6½ minutes and marinate in soy.", "Simmer stock with garlic and ginger for 45 minutes.", "Whisk in miso off the heat.", "Cook noodles, assemble bowls with toppings."],
            Tags = ["noodles", "soup", "comfort", "eggs"],
        },
        new()
        {
            Title = "Greek Salad",
            Summary = "Crunchy cucumber, ripe tomatoes, red onion, olives and a slab of feta.",
            Cuisine = "Greek", Difficulty = Difficulty.Easy, PrepMinutes = 15, CookMinutes = 0, Servings = 4,
            Ingredients = [I("tomatoes", 4), I("cucumber", 1), I("red onion", 1), I("kalamata olives", 100, "g"), I("feta cheese", 200, "g"), I("olive oil", 4, "tbsp"), I("dried oregano", 1, "tsp")],
            Steps = ["Cut vegetables into large chunks.", "Add olives and top with the feta slab.", "Dress with olive oil and oregano just before serving."],
            Tags = ["salad", "vegetarian", "no-cook", "tomato"],
        },
        new()
        {
            Title = "Fudgy Chocolate Brownies",
            Summary = "Dense, crackly-topped brownies with dark chocolate and brown butter.",
            Cuisine = "American", Difficulty = Difficulty.Easy, PrepMinutes = 15, CookMinutes = 25, Servings = 16,
            Ingredients = [I("dark chocolate", 200, "g"), I("butter", 170, "g"), I("sugar", 250, "g"), I("eggs", 3), I("flour", 90, "g"), I("cocoa powder", 30, "g")],
            Steps = ["Brown the butter and melt the chocolate into it.", "Whisk eggs and sugar until pale and thick.", "Fold everything together with flour and cocoa.", "Bake at 180°C for 22–25 minutes; cool completely."],
            Tags = ["dessert", "chocolate", "baking"],
        },
        new()
        {
            Title = "Lemon Garlic Roast Chicken",
            Summary = "Whole chicken roasted over lemons and garlic for crisp skin and juicy meat.",
            Cuisine = "French", Difficulty = Difficulty.Medium, PrepMinutes = 15, CookMinutes = 75, Servings = 4,
            Ingredients = [I("whole chicken", 1.8m, "kg"), I("lemons", 2), I("garlic", 1, "head"), I("thyme", 6, "sprigs"), I("butter", 50, "g"), I("potatoes", 800, "g")],
            Steps = ["Dry-brine the chicken overnight.", "Stuff with lemon, garlic and thyme; rub with butter.", "Roast on potatoes at 210°C for 70–75 minutes.", "Rest 15 minutes before carving."],
            Tags = ["chicken", "roast", "garlic", "comfort"],
        },
    ];
}
