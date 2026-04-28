<template>
  <div class="monitor">
    <!-- 实时统计 -->
    <el-row :gutter="20" class="stat-cards">
      <el-col :span="6">
        <el-card class="stat-card">
          <div class="stat-icon primary">
            <el-icon :size="32"><Collection /></el-icon>
          </div>
          <div class="stat-info">
            <div class="stat-value">{{ realtimeStats.totalTaskCount || 0 }}</div>
            <div class="stat-label">任务总数</div>
          </div>
        </el-card>
      </el-col>

      <el-col :span="6">
        <el-card class="stat-card">
          <div class="stat-icon success">
            <el-icon :size="32"><VideoPlay /></el-icon>
          </div>
          <div class="stat-info">
            <div class="stat-value">{{ realtimeStats.runningTaskCount || 0 }}</div>
            <div class="stat-label">运行中</div>
          </div>
        </el-card>
      </el-col>

      <el-col :span="6">
        <el-card class="stat-card">
          <div class="stat-icon info">
            <el-icon :size="32"><Monitor /></el-icon>
          </div>
          <div class="stat-info">
            <div class="stat-value">{{ realtimeStats.activeNodeCount || 0 }}</div>
            <div class="stat-label">活跃节点</div>
          </div>
        </el-card>
      </el-col>

      <el-col :span="6">
        <el-card class="stat-card">
          <div class="stat-icon warning">
            <el-icon :size="32"><Timer /></el-icon>
          </div>
          <div class="stat-info">
            <div class="stat-value">{{ formatDuration(realtimeStats.uptime || 0) }}</div>
            <div class="stat-label">运行时长</div>
          </div>
        </el-card>
      </el-col>
    </el-row>

    <!-- 连接状态和刷新 -->
    <div class="control-bar">
      <el-tag :type="connected ? 'success' : 'danger'" size="large">
        <el-icon><Connection /></el-icon>
        {{ connected ? '实时监控已连接' : '实时监控未连接' }}
      </el-tag>
      <el-button type="primary" @click="refreshStats">
        <el-icon><Refresh /></el-icon>
        刷新数据
      </el-button>
      <el-button @click="toggleAutoRefresh">
        <el-icon><Timer /></el-icon>
        {{ autoRefresh ? '停止自动刷新' : '开启自动刷新' }}
      </el-button>
    </div>

    <!-- 内容区域 -->
    <el-row :gutter="20">
      <!-- 任务状态分布 -->
      <el-col :span="12">
        <el-card class="status-panel">
          <template #header>
            <div class="panel-header">
              <span>任务状态分布</span>
              <el-tag size="small">实时</el-tag>
            </div>
          </template>

          <div class="status-list">
            <div class="status-item" v-for="status in taskStatusList" :key="status.value">
              <div class="status-left">
                <span class="status-dot" :class="'status-' + status.type"></span>
                <span class="status-label">{{ status.label }}</span>
              </div>
              <div class="status-right">
                <span class="status-count">{{ getStatusCount(status.value) }}</span>
                <el-progress
                  :percentage="getStatusPercent(status.value)"
                  :stroke-width="8"
                  :show-text="false"
                  :color="status.color"
                />
              </div>
            </div>
          </div>
        </el-card>
      </el-col>

      <!-- 今日执行统计 -->
      <el-col :span="12">
        <el-card class="stats-panel">
          <template #header>
            <div class="panel-header">
              <span>今日执行统计</span>
              <el-tag size="small" type="warning">每10秒刷新</el-tag>
            </div>
          </template>

          <div class="today-stats">
            <div class="stat-row">
              <div class="stat-item">
                <div class="stat-num success">{{ todayStats.todaySuccess || 0 }}</div>
                <div class="stat-text">成功次数</div>
              </div>
              <div class="stat-divider"></div>
              <div class="stat-item">
                <div class="stat-num danger">{{ todayStats.todayFail || 0 }}</div>
                <div class="stat-text">失败次数</div>
              </div>
              <div class="stat-divider"></div>
              <div class="stat-item">
                <div class="stat-num primary">{{ todayStats.todayTotal || 0 }}</div>
                <div class="stat-text">总计</div>
              </div>
              <div class="stat-divider"></div>
              <div class="stat-item">
                <div class="stat-num warning">{{ todayStats.successRate || 0 }}%</div>
                <div class="stat-text">成功率</div>
              </div>
            </div>
          </div>
        </el-card>
      </el-col>
    </el-row>

    <!-- 最近执行 -->
    <el-card class="recent-panel">
      <template #header>
        <div class="panel-header">
          <span>最近执行记录</span>
          <el-tag size="small" type="info">最近50条</el-tag>
        </div>
      </template>

      <el-table :data="recentLogs" v-loading="loadingLogs" stripe max-height="400">
        <el-table-column prop="taskName" label="任务名称" min-width="150" />
        <el-table-column prop="taskGroup" label="任务组" width="100" />
        <el-table-column prop="hostName" label="执行节点" width="100" />
        <el-table-column prop="executeStatus" label="状态" width="80">
          <template #default="scope">
            <el-tag :type="getStatusType(scope.row.executeStatus)" size="small">
              {{ getStatusName(scope.row.executeStatus) }}
            </el-tag>
          </template>
        </el-table-column>
        <el-table-column prop="startTime" label="开始时间" width="160">
          <template #default="scope">
            {{ formatTime(scope.row.startTime) }}
          </template>
        </el-table-column>
        <el-table-column prop="elapsedMilliseconds" label="耗时" width="100">
          <template #default="scope">
            <span v-if="scope.row.elapsedMilliseconds != null">
              {{ (scope.row.elapsedMilliseconds / 1000).toFixed(3) }}s
            </span>
            <span v-else>-</span>
          </template>
        </el-table-column>
        <el-table-column prop="message" label="说明" min-width="200" show-overflow-tooltip />
      </el-table>
    </el-card>
  </div>
</template>

<script setup>
import { ref, reactive, computed, onMounted, onUnmounted } from 'vue'
import api from '@/utils/api'
import dayjs from 'dayjs'

const connected = ref(true)
const loadingLogs = ref(false)
const autoRefresh = ref(false)
const refreshTimer = ref(null)

const realtimeStats = reactive({
  totalTaskCount: 0,
  runningTaskCount: 0,
  stoppedTaskCount: 0,
  pausedTaskCount: 0,
  activeNodeCount: 0,
  uptime: 0
})

const todayStats = reactive({
  todayTotal: 0,
  todaySuccess: 0,
  todayFail: 0,
  successRate: 0
})

const recentLogs = ref([])

const taskStatusList = [
  { label: '运行中', value: 1, type: 'success', color: '#67c23a' },
  { label: '已停止', value: 0, type: 'info', color: '#909399' },
  { label: '已暂停', value: 2, type: 'warning', color: '#e6a23c' }
]

const formatTime = (time) => {
  if (!time) return '-'
  return dayjs(time).format('YYYY-MM-DD HH:mm:ss')
}

const formatDuration = (seconds) => {
  if (seconds < 60) return `${seconds}秒`
  if (seconds < 3600) return `${Math.floor(seconds / 60)}分钟`
  if (seconds < 86400) return `${Math.floor(seconds / 3600)}小时`
  return `${Math.floor(seconds / 86400)}天`
}

const getStatusType = (status) => {
  const types = { 0: 'info', 1: 'success', 2: 'danger', 3: 'warning' }
  return types[status] || 'info'
}

const getStatusName = (status) => {
  const names = { 0: '执行中', 1: '成功', 2: '失败', 3: '已取消' }
  return names[status] || '未知'
}

const totalTaskCount = computed(() => {
  return realtimeStats.runningTaskCount + realtimeStats.stoppedTaskCount + realtimeStats.pausedTaskCount
})

const getStatusCount = (status) => {
  switch (status) {
    case 1: return realtimeStats.runningTaskCount || 0
    case 0: return realtimeStats.stoppedTaskCount || 0
    case 2: return realtimeStats.pausedTaskCount || 0
    default: return 0
  }
}

const getStatusPercent = (status) => {
  const count = getStatusCount(status)
  const total = totalTaskCount.value || realtimeStats.totalTaskCount || 1
  return Math.round((count / total) * 100)
}

const refreshStats = async () => {
  try {
    const response = await api.get('/api/task/statistics')
    if (response.data.success) {
      const data = response.data.data
      Object.assign(realtimeStats, data)
    }
  } catch (error) {
    console.error('刷新统计数据失败:', error)
  }
}

const loadTodayStats = async () => {
  try {
    const response = await api.get('/api/tasklog/statistics/today')
    if (response.data.success) {
      const data = response.data.data
      todayStats.todayTotal = data.totalCount || 0
      todayStats.todaySuccess = data.successCount || 0
      todayStats.todayFail = data.failCount || 0
      todayStats.successRate = data.successRate || 0
    }
  } catch (error) {
    console.error('加载今日统计失败:', error)
  }
}

const loadRecentLogs = async () => {
  loadingLogs.value = true
  try {
    const response = await api.get('/api/tasklog/list', { params: { pageIndex: 1, pageSize: 50 } })
    if (response.data.success) {
      recentLogs.value = response.data.data || []
    }
  } catch (error) {
    console.error('加载日志失败:', error)
  } finally {
    loadingLogs.value = false
  }
}

const toggleAutoRefresh = () => {
  autoRefresh.value = !autoRefresh.value

  if (autoRefresh.value) {
    // 开启自动刷新，每10秒刷新一次
    refreshTimer.value = setInterval(() => {
      refreshStats()
      loadTodayStats()
      loadRecentLogs()
    }, 10000)
  } else {
    // 停止自动刷新
    if (refreshTimer.value) {
      clearInterval(refreshTimer.value)
      refreshTimer.value = null
    }
  }
}

onMounted(() => {
  refreshStats()
  loadTodayStats()
  loadRecentLogs()
})

onUnmounted(() => {
  if (refreshTimer.value) {
    clearInterval(refreshTimer.value)
  }
})
</script>

<style lang="scss" scoped>
.monitor {
  .stat-cards {
    margin-bottom: 20px;
  }

  .stat-card {
    :deep(.el-card__body) {
      display: flex;
      align-items: center;
      gap: 16px;
    }
  }

  .stat-icon {
    width: 64px;
    height: 64px;
    border-radius: 8px;
    display: flex;
    align-items: center;
    justify-content: center;

    &.primary {
      background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
      color: #fff;
    }

    &.success {
      background: linear-gradient(135deg, #11998e 0%, #38ef7d 100%);
      color: #fff;
    }

    &.info {
      background: linear-gradient(135deg, #4facfe 0%, #00f2fe 100%);
      color: #fff;
    }

    &.warning {
      background: linear-gradient(135deg, #f093fb 0%, #f5576c 100%);
      color: #fff;
    }
  }

  .stat-info {
    .stat-value {
      font-size: 28px;
      font-weight: bold;
      color: #303133;
    }

    .stat-label {
      font-size: 13px;
      color: #909399;
      margin-top: 4px;
    }
  }

  .control-bar {
    margin-bottom: 20px;
    display: flex;
    align-items: center;
    gap: 16px;
  }

  .panel-header {
    display: flex;
    justify-content: space-between;
    align-items: center;
    font-weight: bold;
  }

  .status-panel {
    .status-list {
      .status-item {
        display: flex;
        justify-content: space-between;
        align-items: center;
        padding: 12px 0;
        border-bottom: 1px solid #ebeef5;

        &:last-child {
          border-bottom: none;
        }

        .status-left {
          display: flex;
          align-items: center;
          gap: 12px;

          .status-dot {
            width: 10px;
            height: 10px;
            border-radius: 50%;

            &.status-success {
              background-color: #67c23a;
            }

            &.status-info {
              background-color: #909399;
            }

            &.status-warning {
              background-color: #e6a23c;
            }
          }

          .status-label {
            font-size: 14px;
            color: #606266;
          }
        }

        .status-right {
          width: 200px;
          text-align: right;

          .status-count {
            font-size: 18px;
            font-weight: bold;
            color: #303133;
            margin-bottom: 8px;
          }
        }
      }
    }
  }

  .stats-panel {
    .today-stats {
      .stat-row {
        display: flex;
        align-items: center;
        justify-content: space-around;
        padding: 20px 0;

        .stat-item {
          text-align: center;

          .stat-num {
            font-size: 36px;
            font-weight: bold;

            &.primary {
              color: #409eff;
            }

            &.success {
              color: #67c23a;
            }

            &.danger {
              color: #f56c6c;
            }

            &.warning {
              color: #e6a23c;
            }
          }

          .stat-text {
            font-size: 13px;
            color: #909399;
            margin-top: 8px;
          }
        }

        .stat-divider {
          width: 1px;
          height: 60px;
          background-color: #ebeef5;
        }
      }
    }
  }

  .recent-panel {
    margin-top: 20px;
  }
}
</style>
