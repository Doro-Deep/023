<template>
  <div class="task-list">
    <!-- 搜索筛选区 -->
    <el-card class="search-card">
      <el-form :inline="true" :model="searchForm" class="search-form">
        <el-form-item label="任务名称">
          <el-input
            v-model="searchForm.taskName"
            placeholder="请输入任务名称"
            clearable
            @keyup.enter="handleSearch"
          />
        </el-form-item>
        <el-form-item label="任务组">
          <el-select v-model="searchForm.taskGroup" placeholder="全部" clearable>
            <el-option
              v-for="group in taskGroups"
              :key="group"
              :label="group"
              :value="group"
            />
          </el-select>
        </el-form-item>
        <el-form-item label="状态">
          <el-select v-model="searchForm.status" placeholder="全部" clearable>
            <el-option label="已停止" :value="0" />
            <el-option label="运行中" :value="1" />
            <el-option label="已暂停" :value="2" />
          </el-select>
        </el-form-item>
        <el-form-item label="类型">
          <el-select v-model="searchForm.taskType" placeholder="全部" clearable>
            <el-option label="周期性任务" :value="0" />
            <el-option label="一次性任务" :value="1" />
          </el-select>
        </el-form-item>
        <el-form-item>
          <el-button type="primary" @click="handleSearch">
            <el-icon><Search /></el-icon>
            搜索
          </el-button>
          <el-button @click="handleReset">
            <el-icon><Refresh /></el-icon>
            重置
          </el-button>
        </el-form-item>
      </el-form>
    </el-card>

    <!-- 工具栏 -->
    <div class="toolbar">
      <el-button type="primary" @click="goToCreate">
        <el-icon><Plus /></el-icon>
        新建任务
      </el-button>
      <el-button @click="loadData">
        <el-icon><Refresh /></el-icon>
        刷新
      </el-button>
    </div>

    <!-- 任务列表 -->
    <el-card>
      <el-table
        :data="taskList"
        v-loading="loading"
        stripe
        @row-dblclick="handleView"
        :default-sort="{ prop: 'createTime', order: 'descending' }"
      >
        <el-table-column prop="taskName" label="任务名称" min-width="150" fixed="left">
          <template #default="scope">
            <div class="task-name-cell">
              <el-icon :color="getTaskColor(scope.row.status)">
                <Timer />
              </el-icon>
              <span>{{ scope.row.taskName }}</span>
            </div>
          </template>
        </el-table-column>
        <el-table-column prop="taskGroup" label="任务组" width="120" />
        <el-table-column prop="taskTypeName" label="类型" width="100">
          <template #default="scope">
            <el-tag :type="scope.row.taskType === 0 ? '' : 'warning'" size="small">
              {{ scope.row.taskTypeName }}
            </el-tag>
          </template>
        </el-table-column>
        <el-table-column prop="cronExpression" label="Cron表达式" width="180" show-overflow-tooltip>
          <template #default="scope">
            <span v-if="scope.row.taskType === 0" class="cron-text">
              {{ scope.row.cronExpression }}
            </span>
            <span v-else class="delay-text">
              延迟 {{ scope.row.delaySeconds || 0 }} 秒
            </span>
          </template>
        </el-table-column>
        <el-table-column prop="targetClass" label="目标类" min-width="200" show-overflow-tooltip>
          <template #default="scope">
            <span class="target-text">
              {{ scope.row.targetClass }}.{{ scope.row.targetMethod }}
            </span>
          </template>
        </el-table-column>
        <el-table-column prop="status" label="状态" width="100">
          <template #default="scope">
            <el-tag :type="getStatusType(scope.row.status)" size="small">
              {{ scope.row.statusName }}
            </el-tag>
          </template>
        </el-table-column>
        <el-table-column prop="lastExecuteTime" label="上次执行" width="160">
          <template #default="scope">
            {{ formatTime(scope.row.lastExecuteTime) }}
          </template>
        </el-table-column>
        <el-table-column prop="nextExecuteTime" label="下次执行" width="160">
          <template #default="scope">
            <span v-if="scope.row.status === 1 && scope.row.nextExecuteTime">
              {{ formatTime(scope.row.nextExecuteTime) }}
            </span>
            <span v-else class="text-muted">-</span>
          </template>
        </el-table-column>
        <el-table-column prop="successRate" label="成功率" width="100">
          <template #default="scope">
            <el-progress
              :percentage="scope.row.successRate"
              :color="getProgressColor(scope.row.successRate)"
              :stroke-width="8"
            />
          </template>
        </el-table-column>
        <el-table-column label="操作" width="280" fixed="right">
          <template #default="scope">
            <el-button
              v-if="scope.row.status === 0"
              type="primary"
              link
              size="small"
              @click="handleStart(scope.row)"
            >
              启动
            </el-button>
            <el-button
              v-if="scope.row.status === 1"
              type="warning"
              link
              size="small"
              @click="handlePause(scope.row)"
            >
              暂停
            </el-button>
            <el-button
              v-if="scope.row.status === 2"
              type="success"
              link
              size="small"
              @click="handleResume(scope.row)"
            >
              恢复
            </el-button>
            <el-button
              v-if="scope.row.status !== 0"
              type="danger"
              link
              size="small"
              @click="handleStop(scope.row)"
            >
              停止
            </el-button>
            <el-button
              type="info"
              link
              size="small"
              @click="handleTrigger(scope.row)"
            >
              立即执行
            </el-button>
            <el-button
              type="primary"
              link
              size="small"
              @click="handleEdit(scope.row)"
            >
              编辑
            </el-button>
            <el-button
              type="danger"
              link
              size="small"
              @click="handleDelete(scope.row)"
            >
              删除
            </el-button>
          </template>
        </el-table-column>
      </el-table>

      <!-- 分页 -->
      <el-pagination
        v-model:current-page="pagination.pageIndex"
        v-model:page-size="pagination.pageSize"
        :page-sizes="[10, 20, 50, 100]"
        :total="pagination.total"
        layout="total, sizes, prev, pager, next, jumper"
        @size-change="loadData"
        @current-change="loadData"
        class="pagination"
      />
    </el-card>
  </div>
</template>

<script setup>
import { ref, reactive, onMounted } from 'vue'
import { useRouter } from 'vue-router'
import api from '@/utils/api'
import { ElMessage, ElMessageBox } from 'element-plus'
import dayjs from 'dayjs'

const router = useRouter()

const loading = ref(false)
const taskList = ref([])
const taskGroups = ref([])

const searchForm = reactive({
  taskName: '',
  taskGroup: '',
  status: null,
  taskType: null
})

const pagination = reactive({
  pageIndex: 1,
  pageSize: 20,
  total: 0
})

const formatTime = (time) => {
  if (!time) return '-'
  return dayjs(time).format('YYYY-MM-DD HH:mm:ss')
}

const getStatusType = (status) => {
  const types = { 0: 'info', 1: 'success', 2: 'warning' }
  return types[status] || 'info'
}

const getTaskColor = (status) => {
  const colors = { 0: '#909399', 1: '#67c23a', 2: '#e6a23c' }
  return colors[status] || '#909399'
}

const getProgressColor = (rate) => {
  if (rate >= 90) return '#67c23a'
  if (rate >= 70) return '#e6a23c'
  return '#f56c6c'
}

const loadTaskGroups = async () => {
  try {
    const response = await api.get('/api/task/groups')
    if (response.data.success) {
      taskGroups.value = response.data.data || []
    }
  } catch (error) {
    console.error('加载任务组失败:', error)
  }
}

const loadData = async () => {
  loading.value = true
  try {
    const params = {
      pageIndex: pagination.pageIndex,
      pageSize: pagination.pageSize,
      ...searchForm
    }

    // 清除空值
    Object.keys(params).forEach(key => {
      if (params[key] === '' || params[key] === null) {
        delete params[key]
      }
    })

    const response = await api.get('/api/task/list', { params })
    if (response.data.success) {
      taskList.value = response.data.data || []
      pagination.total = response.data.total
    }
  } catch (error) {
    console.error('加载任务列表失败:', error)
  } finally {
    loading.value = false
  }
}

const handleSearch = () => {
  pagination.pageIndex = 1
  loadData()
}

const handleReset = () => {
  searchForm.taskName = ''
  searchForm.taskGroup = ''
  searchForm.status = null
  searchForm.taskType = null
  pagination.pageIndex = 1
  loadData()
}

const goToCreate = () => {
  router.push('/tasks/create')
}

const handleView = (row) => {
  // 双击查看日志
  router.push({ path: '/logs', query: { taskId: row.id } })
}

const handleEdit = (row) => {
  router.push(`/tasks/edit/${row.id}`)
}

const handleDelete = async (row) => {
  try {
    await ElMessageBox.confirm(
      `确定要删除任务「${row.taskName}」吗？`,
      '删除确认',
      { confirmButtonText: '确定', cancelButtonText: '取消', type: 'warning' }
    )

    await api.delete(`/api/task/${row.id}`)
    ElMessage.success('删除成功')
    loadData()
  } catch (error) {
    if (error !== 'cancel') {
      console.error('删除失败:', error)
    }
  }
}

const handleStart = async (row) => {
  try {
    await api.post(`/api/task/${row.id}/start`)
    ElMessage.success('任务已启动')
    loadData()
  } catch (error) {
    console.error('启动失败:', error)
  }
}

const handleStop = async (row) => {
  try {
    await ElMessageBox.confirm(
      `确定要停止任务「${row.taskName}」吗？`,
      '操作确认',
      { confirmButtonText: '确定', cancelButtonText: '取消', type: 'warning' }
    )

    await api.post(`/api/task/${row.id}/stop`)
    ElMessage.success('任务已停止')
    loadData()
  } catch (error) {
    if (error !== 'cancel') {
      console.error('停止失败:', error)
    }
  }
}

const handlePause = async (row) => {
  try {
    await api.post(`/api/task/${row.id}/pause`)
    ElMessage.success('任务已暂停')
    loadData()
  } catch (error) {
    console.error('暂停失败:', error)
  }
}

const handleResume = async (row) => {
  try {
    await api.post(`/api/task/${row.id}/resume`)
    ElMessage.success('任务已恢复')
    loadData()
  } catch (error) {
    console.error('恢复失败:', error)
  }
}

const handleTrigger = async (row) => {
  try {
    await api.post(`/api/task/${row.id}/trigger`)
    ElMessage.success('任务已触发立即执行')
  } catch (error) {
    console.error('触发失败:', error)
  }
}

onMounted(() => {
  loadTaskGroups()
  loadData()
})
</script>

<style lang="scss" scoped>
.task-list {
  .search-card {
    margin-bottom: 20px;
  }

  .toolbar {
    margin-bottom: 20px;
  }

  .task-name-cell {
    display: flex;
    align-items: center;
    gap: 8px;

    .el-icon {
      font-size: 18px;
    }
  }

  .cron-text {
    font-family: 'Consolas', monospace;
    font-size: 12px;
    color: #409eff;
  }

  .delay-text {
    color: #e6a23c;
  }

  .target-text {
    font-family: 'Consolas', monospace;
    font-size: 12px;
  }

  .text-muted {
    color: #c0c4cc;
  }

  .pagination {
    margin-top: 20px;
    display: flex;
    justify-content: flex-end;
  }
}
</style>
