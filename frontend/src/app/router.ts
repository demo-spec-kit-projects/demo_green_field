import { createRouter, createWebHistory } from 'vue-router'

export const router = createRouter({
  history: createWebHistory(),
  routes: [
    { path: '/', redirect: '/users' },
    {
      path: '/users',
      component: () => import('../modules/users/UsersPage.vue')
    },
    {
      path: '/roles',
      component: () => import('../modules/roles/RolesPage.vue')
    },
    {
      path: '/memberships',
      component: () => import('../modules/memberships/MembershipsPage.vue')
    },
    {
      path: '/audit',
      component: () => import('../modules/audit/AuditPage.vue')
    }
  ]
})
