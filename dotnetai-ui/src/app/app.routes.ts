import { Routes } from '@angular/router';

export const routes: Routes = [
  { path: '', redirectTo: 'chat', pathMatch: 'full' },
  {
    path: 'chat',
    loadComponent: () => import('./features/general-chat/general-chat').then(m => m.GeneralChat)
  },
  {
    path: 'agent',
    loadComponent: () => import('./features/agent-chat/agent-chat').then(m => m.AgentChat)
  },
  { path: '**', redirectTo: 'chat' }
];
