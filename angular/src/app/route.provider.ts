import { RoutesService, eLayoutType } from '@abp/ng.core';
import { inject, provideAppInitializer } from '@angular/core';

export const APP_ROUTE_PROVIDER = [
  provideAppInitializer(() => {
    configureRoutes();
  }),
];

function configureRoutes() {
  const routes = inject(RoutesService);
  routes.add([
    {
      path: '/',
      name: '::Menu:Home',
      iconClass: 'fas fa-home',
      order: 1,
      layout: eLayoutType.application,
    },
    {
      path: '/my-pantry',
      name: '::Menu:MyPantry',
      iconClass: 'fas fa-box-open',
      order: 2,
      layout: eLayoutType.application,
    },
    {
      path: '/product-search',
      name: '::Menu:ProductSearch',
      iconClass: 'fas fa-barcode',
      order: 3,
      layout: eLayoutType.application,
    },
    {
      path: '/preferences',
      name: '::Menu:Preferences',
      iconClass: 'fas fa-heart',
      order: 4,
      layout: eLayoutType.application,
    },
    {
      path: '/profile',
      name: '::Menu:Profile',
      iconClass: 'fas fa-user-circle',
      order: 5,
      layout: eLayoutType.application,
    },
    {
      path: '/integration-metrics',
      name: '::Menu:IntegrationMetrics',
      iconClass: 'fas fa-chart-line',
      order: 6,
      layout: eLayoutType.application,
      requiredPolicy: 'SmartPantry.Metricas',
    }
  ]);
}
