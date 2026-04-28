import { createRouter, createWebHistory } from 'vue-router'
import { useUserStore } from '@/stores/user'

const routes = [
  {
    path: '/login',
    name: 'Login',
    component: () => import('@/views/Login.vue'),
    meta: { title: '登录', requiresAuth: false }
  },
  {
    path: '/',
    component: () => import('@/layouts/MainLayout.vue'),
    redirect: '/dashboard',
    children: [
      {
        path: 'dashboard',
        name: 'Dashboard',
        component: () => import('@/views/Dashboard.vue'),
        meta: { title: '工作台', requiresAuth: true }
      },
      {
        path: 'tasks',
        name: 'TaskList',
        component: () => import('@/views/TaskList.vue'),
        meta: { title: '任务管理', requiresAuth: true }
      },
      {
        path: 'tasks/create',
        name: 'TaskCreate',
        component: () => import('@/views/TaskEdit.vue'),
        meta: { title: '创建任务', requiresAuth: true }
      },
      {
        path: 'tasks/edit/:id',
        name: 'TaskEdit',
        component: () => import('@/views/TaskEdit.vue'),
        meta: { title: '编辑任务', requiresAuth: true }
      },
      {
        path: 'logs',
        name: 'LogList',
        component: () => import('@/views/LogList.vue'),
        meta: { title: '执行日志', requiresAuth: true }
      },
      {
        path: 'monitor',
        name: 'Monitor',
        component: () => import('@/views/Monitor.vue'),
        meta: { title: '实时监控', requiresAuth: true }
      }
    ]
  }
]

const router = createRouter({
  history: createWebHistory(),
  routes
})

// 路由守卫
router.beforeEach(async (to, from, next) => {
  document.title = to.meta.title ? `${to.meta.title} - 任务调度平台` : '任务调度平台'

  const userStore = useUserStore()
  const token = localStorage.getItem('token')

  // 需要登录才能访问
  if (to.meta.requiresAuth !== false) {
    if (!token) {
      next({ path: '/login', query: { redirect: to.fullPath } })
      return
    }

    // 检查用户信息是否已加载
    if (!userStore.userInfo && token) {
      try {
        await userStore.getUserInfo()
      } catch (error) {
        localStorage.removeItem('token')
        next({ path: '/login' })
        return
      }
    }
  }

  // 已登录用户访问登录页，跳转到首页
  if (to.path === '/login' && token) {
    next({ path: '/dashboard' })
    return
  }

  next()
})

export default router
