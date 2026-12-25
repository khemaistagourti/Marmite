import { ContainerType, MealType, UtensilType } from './models';

/**
 * Contenant obligatoire par type de repas — miroir de `MealRequirements` côté domaine (BR-251).
 * Utilisé pour guider la saisie ; le serveur reste l'autorité et refuse une offre sans contenant
 * adapté (BR-112, BR-113).
 */
export const REQUIRED_CONTAINER: Record<MealType, ContainerType> = {
  MainDish: 'FoodBox',
  Soup: 'SoupContainer',
  Salad: 'FoodBox',
  Dessert: 'FoodBox',
  Bakery: 'Bag',
  Beverage: 'Cup',
};

/** Ustensile recommandé (non bloquant) par type de repas (BR-252). */
export const RECOMMENDED_UTENSIL: Partial<Record<MealType, UtensilType>> = {
  Soup: 'Spoon',
  Salad: 'Fork',
  Bakery: 'Napkin',
};
