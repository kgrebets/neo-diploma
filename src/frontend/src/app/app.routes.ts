import { Routes } from '@angular/router';
import { Home } from './pages/home/home';

export const routes: Routes = [
  { path: '', component: Home, title: 'BuyKo — порівняння цін на товари для тварин' },
  {
    path: 'catalog',
    loadComponent: () => import('./pages/catalog/catalog').then((m) => m.Catalog),
    title: 'Каталог — BuyKo',
  },
  {
    path: 'product/:id',
    loadComponent: () => import('./pages/product/product-page').then((m) => m.ProductPage),
    title: 'Товар — BuyKo', // replaced with the product name once it loads
  },
  {
    path: 'cart',
    loadComponent: () => import('./pages/cart/cart-page').then((m) => m.CartPage),
    title: 'Кошик — BuyKo',
  },
  {
    path: 'saved-carts',
    loadComponent: () => import('./pages/saved-carts/saved-carts-page').then((m) => m.SavedCartsPage),
    title: 'Збережені кошики — BuyKo',
  },
  { path: '**', redirectTo: '' },
];
