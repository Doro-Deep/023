<template>
  <div class="dashboard">
    <!-- 统计卡片 -->
    <el-row :gutter="20" class="stat-cards">
      <el-col :span="6">
        <el-card class="stat-card stat-card-primary">
          <div class="stat-content">
            <div class="stat-text">任务总数</div>
            <div class="stat-value">{{ statistics.totalTaskCount || 0 }}</div>
            <div class="stat-footer">
              <span>运行中: {{ statistics.runningTaskCount || 0 }}</span>
            </div>
          </div>
          <div class="stat-icon">
            <el-icon :size="48"><Collection /></el-icon>
          </div>
        </el-card>
      </el-col>

      <el-col :span="6">
        <el-card class="stat-card stat-card-success">
          <div class="stat-content">
            <div class="stat-text">今日执行</div>
            <div class="stat-value">{{ statistics.todayTotal || 0 }}</div>
            <div class="stat-footer">
              <span>成功率: {{ statistics.todaySuccessRate || 0 }}%</span>
            </div>
          </div>
          <div class="stat-icon">
            <el-icon :size="48"><TrendCharts /></el-icon>
          </div>
        </el-card>
      </el-col>

      <el-col :span="6">
        <el-card class="stat-card stat-card-warning">
          <div class="stat-content">
            <div class="stat-text">今日成功</div>
            <div class="stat-value">{{ statistics.todaySuccess || 0 }}</div>
            <div class="stat-footer">
              <span>停止任务: {{ statistics.stoppedTaskCount || 0 }}</span>
            </div>
          </div>
          <div class="stat-icon">
            <el-icon :size="48"><CircleCheck /></el-icon>
          </div>
        </el-card>
      </el-col>

      <el-col :span="6">
        <el-card class="stat-card stat-card-danger">
          <div class="stat-content">
            <div class="stat-text">今日失败</div>
            <div class="stat-value">{{ statistics.todayFail || 0 }}</div>
            <div class="stat-footer">
              <span>活跃节点: {{ statistics.activeNodeCount || 0 }}</span>
            </div>
          </div>
          <div class="stat-icon">
            <el-icon :size="48"><CircleClose /></el-icon>
          </div>
        </el-card>
      </el-col>
    </el-row>

    <!-- 快捷操作 -->
    <el-card class="quick-actions">
      <template #header>
        <div class="card-header">
          <span>快捷操作</span>
        </div>
      </template>

      <el-row :gutter="20">
        <el-col :span="4">
          <div class="action-item" @click="goToCreateTask">
            <el-icon :size="32" color="#409EFF"><Plus /></el-icon>
            <span>创建任务</span>
          </div>
        </el-col>
        <el-col :span="4">
          <div class="action-item" @click="goToTaskList">
            <el-icon :size="32" color="#67C23A"><List /></el-icon>
            <span>任务列表</span>
          </div>
        </el-col>
        <el-col :span="4">
          <div class="action-item" @click="goToLogs">
            <el-icon :size="32" color="#E6A23C"><Document /></el-icon>
            <span>执行日志</span>
          </div>
        </el-col>
        <el-col :span="4">
          <div class="action-item" @click="goToMonitor">
            <el-icon :size="32" color="#909399"><Monitor /></el-icon>
            <span>实时监控</span>
          </div>
        </el-col>
        <el-col :span="4">
          <div class="action-item" @click="refreshData">
            <el-icon :size="32" color="#F56C6C"><Refresh /></el-icon>
            <span>刷新数据</span>
          </div>
        </el-col>
        <el-col :span="4">
          <div class="action-item" @click="showCronHelper">
            <el-icon :size="32" color="#722ed1"><Timer /></el-icon>
            <span>Cron工具</span>
          </div>
        </el-col>
      </el-row>
    </el-card>

    <!-- 最近执行日志 -->
    <el-row :gutter="20">
      <el-col :span="16">
        <el-card class="recent-logs">
          <template #header>
            <div class="card-header">
              <span>最近执行记录</span>
              <el-button type="primary" link @click="goToLogs">查看全部</el-button>
            </div>
          </template>

          <el-table :data="recentLogs" v-loading="loadingLogs" stripe>
            <el-table-column prop="taskName" label="任务名称" min-width="150" />
            <el-table-column prop="taskGroup" label="任务组" width="100" />
            <el-table-column prop="executeStatus" label="状态" width="100">
              <template #default="scope">
                <el-tag :type="getStatusType(scope.row.executeStatus)" size="small">
                  {{ getStatusName(scope.row.executeStatus) }}
                </el-tag>
              </template>
            </el-table-column>
            <el-table-column prop="startTime" label="开始时间" width="180">
              <template #default="scope">
                {{ formatTime(scope.row.startTime) }}
              </template>
            </el-table-column>
            <el-table-column prop="elapsedTimeFormatted" label="耗时" width="100">
              <template #default="scope">
                {{ scope.row.elapsedMilliseconds ? (scope.row.elapsedMilliseconds / 1000).toFixed(3) + 's' : '-' }}
              </template>
            </el-table-column>
            <el-table-column prop="message" label="说明" min-width="200" show-overflow-tooltip />
          </el-table>
        </el-card>
      </el-col>

      <!-- 示例任务 -->
      <el-col :span="8">
        <el-card class="sample-jobs">
          <template #header>
            <div class="card-header">
              <span>示例任务</span>
            </div>
          </template>

          <el-timeline>
            <el-timeline-item
              v-for="(job, index) in sampleJobs"
              :key="index"
              :type="job.type"
              :timestamp="job.desc"
              placement="top"
            >
              <el-card class="timeline-card">
                <h4>{{ job.name }}</h4>
                <p>{{ job.target }}</p>
              </el-card>
            </el-timeline-item>
          </el-timeline>
        </el-card>
      </el-col>
    </el-row>

    <!-- Cron表达式助手对话框 -->
    <el-dialog v-model="cronDialogVisible" title="Cron表达式助手" width="600px">
      <el-form label-width="100px">
        <el-form-item label="Cron表达式">
          <el-input
            v-model="cronTest"
            placeholder="请输入Cron表达式，如: 0 0 12 * * ?"
            @blur="validateCron"
          />
        </el-form-item>
        <el-form-item label="验证结果">
          <span :class="['cron-result', cronValid ? 'valid' : 'invalid']">
            {{ cronValid ? '✓ 表达式有效' : '✗ 表达式无效' }}
          </span>
        </el-form-item>
        <el-form-item label="下次执行时间" v-if="cronValid && nextFireTimes.length > 0">
          <div class="fire-times">
            <div v-for="(time, index) in nextFireTimes" :key="index" class="fire-time-item">
              <span class="index">{{ index + 1 }}.</span>
              <span>{{ formatTime(time) }}</span>
            </div>
          </div>
        </el-form-item>
        <el-form-item label="常用表达式">
          <div class="cron-presets">
            <el-tag
              v-for="preset in cronPresets"
              :key="preset.value"
              class="preset-tag"
              @click="selectPreset(preset.value)"
            >
              {{ preset.label }}
              <span class="preset-value">{{ preset.value }}</span>
            </el-tag>
          </div>
        </el-form-item>
      </el-form>
    </el-dialog>
  </div>
</template>

<script setup>
import { ref, reactive, onMounted } from 'vue'
import { useRouter } from 'vue-router'
import api from '@/utils/api'
import { ElMessage } from 'element-plus'
import dayjs from 'dayjs'

const router = useRouter()

const statistics = reactive({
  totalTaskCount: 0,
  runningTaskCount: 0,
  stoppedTaskCount: 0,
  todayTotal: 0,
  todaySuccess: 0,
  todayFail: 0,
  todaySuccessRate: 0,
  activeNodeCount: 0
})

const recentLogs = ref([])
const loadingLogs = ref(false)

const cronDialogVisible = ref(false)
const cronTest = ref('0 0 12 * * ?')
const cronValid = ref(false)
const nextFireTimes = ref([])

const sampleJobs = ref([
  { name: 'Hello World任务', target: 'SampleJobs.HelloWorld', type: 'primary', desc: '最简单的测试任务' },
  { name: '带参数任务', target: 'SampleJobs.TaskWithParameters', type: 'success', desc: '支持传入参数' },
  { name: '失败重试任务', target: 'SampleJobs.TaskWithRandomFailure', type: 'warning', desc: '测试重试机制' },
  { name: '长时间运行任务', target: 'SampleJobs.LongRunningTask', type: 'info', desc: '模拟耗时操作' }
])

const cronPresets = [
  { label: '每秒执行', value: '* * * * * ?' },
  { label: '每5秒执行', value: '0/5 * * * * ?' },
  { label: '每分钟执行', value: '0 * * * * ?' },
  { label: '每小时执行', value: '0 0 * * * ?' },
  { label: '每天12点执行', value: '0 0 12 * * ?' },
  { label: '每天12:00和18:00', value: '0 0 12,18 * * ?' },
  { label: '每周一10点', value: '0 0 10 ? * 2' },
  { label: '每月1号10点', value: '0 0 10 1 * ?' }
]

const formatTime = (time) => {
  if (!time) return '-'
  return dayjs(time).format('YYYY-MM-DD HH:mm:ss')
}

const getStatusType = (status) => {
  const types = { 0: 'info', 1: 'success', 2: 'danger', 3: 'warning' }
  return types[status] || 'info'
}

const getStatusName = (status) => {
  const names = { 0: '执行中', 1: '成功', 2: '失败', 3: '已取消' }
  return names[status] || '未知'
}

const loadStatistics = async () => {
  try {
    const response = await api.get('/api/task/statistics')
    if (response.data.success) {
      const data = response.data.data
      Object.assign(statistics, data)
    }
  } catch (error) {
    console.error('加载统计数据失败:', error)
  }
}

const loadRecentLogs = async () => {
  loadingLogs.value = true
  try {
    const response = await api.get('/api/tasklog/list', { params: { pageIndex: 1, pageSize: 10 } })
    if (response.data.success) {
      recentLogs.value = response.data.data || []
    }
  } catch (error) {
    console.error('加载日志失败:', error)
  } finally {
    loadingLogs.value = false
  }
}

const validateCron = async () => {
  if (!cronTest.value) {
    cronValid.value = false
    nextFireTimes.value = []
    return
  }

  try {
    const response = await api.get('/api/task/validate-cron', { params: { expression: cronTest.value } })
    if (response.data.success) {
      cronValid.value = response.data.data.isValid
      nextFireTimes.value = response.data.data.nextFireTimes || []
    }
  } catch (error) {
    cronValid.value = false
  }
}

const selectPreset = (value) => {
  cronTest.value = value
  validateCron()
}

const showCronHelper = () => {
  cronDialogVisible.value = true
  validateCron()
}

const goToCreateTask = () => router.push('/tasks/create')
const goToTaskList = () => router.push('/tasks')
const goToLogs = () => router.push('/logs')
const goToMonitor = () => router.push('/monitor')

const refreshData = () => {
  loadStatistics()
  loadRecentLogs()
  ElMessage.success('数据已刷新')
}

onMounted(() => {
  loadStatistics()
  loadRecentLogs()
})
</script>

<style lang="scss" scoped>
.dashboard {
  .stat-cards {
    margin-bottom: 20px;
  }

  .stat-card {
    border-radius: 8px;
    overflow: hidden;

    :deep(.el-card__body) {
      display: flex;
      align-items: center;
      justify-content: space-between;
      padding: 20px;
    }

    &-primary {
      background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
      color: #fff;
    }

    &-success {
      background: linear-gradient(135deg, #11998e 0%, #38ef7d 100%);
      color: #fff;
    }

    &-warning {
      background: linear-gradient(135deg, #f093fb 0%, #f5576c 100%);
      color: #fff;
    }

    &-danger {
      background: linear-gradient(135deg, #eb3349 0%, #f45c43 100%);
      color: #fff;
    }
  }

  .stat-content {
    .stat-text {
      font-size: 14px;
      opacity: 0.9;
    }

    .stat-value {
      font-size: 32px;
      font-weight: bold;
      margin: 8px 0;
    }

    .stat-footer {
      font-size: 12px;
      opacity: 0.8;
    }
  }

  .stat-icon {
    opacity: 0.3;
  }

  .quick-actions {
    margin-bottom: 20px;

    .card-header {
      display: flex;
      justify-content: space-between;
      align-items: center;
      font-weight: bold;
    }

    .action-item {
      display: flex;
      flex-direction: column;
      align-items: center;
      padding: 20px;
      cursor: pointer;
      border-radius: 8px;
      transition: all 0.3s;

      &:hover {
        background-color: #f5f7fa;
        transform: translateY(-2px);
      }

      span {
        margin-top: 8px;
        font-size: 14px;
        color: #606266;
      }
    }
  }

  .recent-logs, .sample-jobs {
    height: 400px;

    .card-header {
      display: flex;
      justify-content: space-between;
      align-items: center;
      font-weight: bold;
    }

    :deep(.el-card__body) {
      height: calc(100% - 60px);
      overflow-y: auto;
    }
  }

  .sample-jobs {
    .timeline-card {
      h4 {
        margin: 0 0 5px;
        font-size: 14px;
        color: #303133;
      }

      p {
        margin: 0;
        font-size: 12px;
        color: #909399;
        font-family: 'Consolas', monospace;
      }
    }
  }

  .cron-result {
    font-weight: bold;

    &.valid {
      color: #67c23a;
    }

    &.invalid {
      color: #f56c6c;
    }
  }

  .fire-times {
    .fire-time-item {
      padding: 4px 0;
      font-family: 'Consolas', monospace;

      .index {
        color: #909399;
        margin-right: 8px;
      }
    }
  }

  .cron-presets {
    display: flex;
    flex-wrap: wrap;
    gap: 8px;

    .preset-tag {
      display: flex;
      flex-direction: column;
      align-items: flex-start;
      padding: 8px 12px;
      cursor: pointer;
      transition: all 0.2s;

      &:hover {
        transform: scale(1.05);
      }

      .preset-value {
        font-size: 11px;
        margin-top: 2px;
        font-family: 'Consolas', monospace;
        opacity: 0.8;
      }
    }
  }
}
</style>
