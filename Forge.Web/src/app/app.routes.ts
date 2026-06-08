import { Routes } from '@angular/router';
import { LoginComponent } from './auth/login/login.component';
import { HomeComponent } from './home/home.component';
import { authGuard } from './auth/auth.guard';
import { requireClaims } from './auth/claims.guard';
import { DashboardComponent } from './features/dashboard/dashboard.component';
import { UsersComponent } from './features/users/users.component';
import { UserFormComponent } from './features/users/user-form.component';
import { RolesComponent } from './features/roles/roles.component';
import { RoleFormComponent } from './features/roles/role-form.component';
import { OperationTypesComponent } from './features/operation-types/operation-types.component';
import { OperationTypeFormComponent } from './features/operation-types/operation-type-form.component';
import { WorkStationsComponent } from './features/work-stations/work-stations.component';
import { WorkStationFormComponent } from './features/work-stations/work-station-form.component';
import { UnitsComponent } from './features/units/units.component';
import { UnitFormComponent } from './features/units/unit-form.component';
import { ProductsComponent } from './features/products/products.component';
import { ProductFormComponent } from './features/products/product-form.component';
import { ContractorsComponent } from './features/contractors/contractors.component';
import { ContractorFormComponent } from './features/contractors/contractor-form.component';
import { ProductionOrdersComponent } from './features/production-orders/production-orders.component';
import { ProductionOrderFormComponent } from './features/production-orders/production-order-form.component';
import { TechnologyFormComponent } from './features/technologies/technology-form.component';
import { TechnologiesComponent } from './features/technologies/technologies.component';
import { SettingsComponent } from './features/settings/settings.component';
import { UserSettingsComponent } from './features/user-settings/user-settings.component';

export const routes: Routes = [
  { path: 'login', component: LoginComponent },
  {
    path: '',
    component: HomeComponent,
    canActivate: [authGuard],
    children: [
      { path: 'home', component: DashboardComponent },
      { path: 'users', component: UsersComponent, canActivate: [requireClaims('Users.Read')] },
      { path: 'users/new', component: UserFormComponent, canActivate: [requireClaims('Users.Create')] },
      { path: 'users/:id/edit', component: UserFormComponent, canActivate: [requireClaims('Users.Update')] },
      { path: 'roles', component: RolesComponent, canActivate: [requireClaims('Roles.Read')] },
      { path: 'roles/new', component: RoleFormComponent, canActivate: [requireClaims('Roles.Create')] },
      { path: 'roles/:id/edit', component: RoleFormComponent, canActivate: [requireClaims('Roles.Update')] },
      { path: 'operation-types', component: OperationTypesComponent, canActivate: [requireClaims('OperationTypes.Read')] },
      { path: 'operation-types/new', component: OperationTypeFormComponent, canActivate: [requireClaims('OperationTypes.Create')] },
      { path: 'work-stations', component: WorkStationsComponent, canActivate: [requireClaims('WorkStations.Read')] },
      { path: 'work-stations/new', component: WorkStationFormComponent, canActivate: [requireClaims('WorkStations.Create')] },
      { path: 'work-stations/:id/edit', component: WorkStationFormComponent, canActivate: [requireClaims('WorkStations.Update')] },
      { path: 'units', component: UnitsComponent, canActivate: [requireClaims('Units.Read')] },
      { path: 'units/new', component: UnitFormComponent, canActivate: [requireClaims('Units.Create')] },
      { path: 'units/:id/edit', component: UnitFormComponent, canActivate: [requireClaims('Units.Update')] },
      { path: 'products', component: ProductsComponent, canActivate: [requireClaims('Products.Read')] },
      { path: 'products/new', component: ProductFormComponent, canActivate: [requireClaims('Products.Create')] },
      { path: 'products/:id/edit', component: ProductFormComponent, canActivate: [requireClaims('Products.Update')] },
      { path: 'contractors', component: ContractorsComponent, canActivate: [requireClaims('Contractors.Read')] },
      { path: 'contractors/new', component: ContractorFormComponent, canActivate: [requireClaims('Contractors.Create')] },
      { path: 'contractors/:id/edit', component: ContractorFormComponent, canActivate: [requireClaims('Contractors.Update')] },
      { path: 'production-orders', component: ProductionOrdersComponent },
      { path: 'production-orders/new', component: ProductionOrderFormComponent },
      { path: 'technologies', component: TechnologiesComponent, canActivate: [requireClaims('Technologies.Read')] },
      { path: 'technologies/new', component: TechnologyFormComponent, canActivate: [requireClaims('Technologies.Create')] },
      { path: 'technologies/:id/edit', component: TechnologyFormComponent, canActivate: [requireClaims('Technologies.Update')] },
      { path: 'admin/settings', component: SettingsComponent },
      { path: 'settings/user', component: UserSettingsComponent },
      { path: '', pathMatch: 'full', redirectTo: 'home' }
    ]
  },
  { path: '**', redirectTo: '' }
];
