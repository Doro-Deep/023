import { defineStore } from 'pinia'
import { ref, computed } from 'vue'
import api from '@/utils/api'

export const useUserStore = defineStore('user', () => {
  // 状态
  const userInfo = ref(null)
  const token = ref(localStorage.getItem('token') || '')

  // 计算属性
  const isLoggedIn = computed(() => !!token.value)
  const userName = computed(() => userInfo.value?.realName || userInfo.value?.userName || '')
  const roles = computed(() => userInfo.value?.roles || [])
  const permissions = computed(() => userInfo.value?.permissions || [])

  // 检查是否有指定角色
  const hasRole = (roleCode) => {
    return roles.value.includes(roleCode)
  }

  // 检查是否有指定权限
  const hasPermission = (permissionCode) => {
    return permissions.value.includes(permissionCode)
  }

  // 检查是否为管理员
  const isAdmin = computed(() => {
    return hasRole('SUPER_ADMIN') || hasRole('ADMIN')
  })

  // 登录
  const login = async (username, password) => {
    const response = await api.post('/api/auth/login', {
      userName: username,
      password: password
    })

    if (response.data.success) {
      const data = response.data.data
      token.value = data.token
      userInfo.value = data.userInfo
      localStorage.setItem('token', data.token)
    }

    return response.data
  }

  // 获取用户信息
  const getUserInfo = async () => {
    const response = await api.get('/api/auth/current')
    if (response.data.success) {
      userInfo.value = response.data.data
    }
    return response.data
  }

  // 登出
  const logout = () => {
    userInfo.value = null
    token.value = ''
    localStorage.removeItem('token')
  }

  return {
    // 状态
    userInfo,
    token,
    // 计算属性
    isLoggedIn,
    userName,
    roles,
    permissions,
    isAdmin,
    // 方法
    hasRole,
    hasPermission,
    login,
    getUserInfo,
    logout
  }
})
