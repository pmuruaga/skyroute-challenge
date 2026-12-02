import { Routes } from '@angular/router';

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'search' },
  {
    path: 'search',
    loadComponent: () => import('./features/search/search-page').then((m) => m.SearchPage),
  },
  {
    path: 'booking/confirmation/:reference',
    loadComponent: () =>
      import('./features/booking/confirmation-page').then((m) => m.ConfirmationPage),
  },
  {
    path: 'booking/:offerId',
    loadComponent: () => import('./features/booking/booking-page').then((m) => m.BookingPage),
  },
  { path: '**', redirectTo: 'search' },
];
