namespace DnevnikPitaniya;

public static class InitialProducts
{
    public static ProductInfo[] Create() =>
    [
        new("Овсяная каша", 68, 2.4m, 1.4m, 12) { Category = "Крупы и макароны" },
        new("Банан", 89, 1.1m, 0.3m, 22.8m) { Category = "Фрукты и ягоды" },
        new("Яблоко", 52, 0.3m, 0.2m, 14) { Category = "Фрукты и ягоды" },
        new("Куриная грудка", 165, 31, 3.6m, 0) { Category = "Мясо и птица" },
        new("Рис варёный", 130, 2.7m, 0.3m, 28) { Category = "Крупы и макароны" },
        new("Гречка варёная", 110, 4.2m, 1.1m, 21.3m) { Category = "Крупы и макароны" },
        new("Яйцо", 157, 12.7m, 10.9m, 0.7m) { Category = "Яйца" },
        new("Творог", 121, 17, 5, 1.8m) { Category = "Молочные продукты" },
        new("Огурец", 15, 0.8m, 0.1m, 3.6m) { Category = "Овощи" },
        new("Помидор", 18, 0.9m, 0.2m, 3.9m) { Category = "Овощи" },
        new("Картофель", 77, 2, 0.1m, 17) { Category = "Овощи" },
        new("Греческий йогурт", 97, 9, 5, 3.6m) { Category = "Молочные продукты" }
    ];
}
