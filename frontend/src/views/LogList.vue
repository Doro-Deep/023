<template>
  <div class="log-list">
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
        <el-form-item label="执行状态">
          <el-select v-model="searchForm.executeStatus" placeholder="全部" clearable>
            <el-option label="执行中" :value="0" />
            <el-option label="成功" :value="1" />
            <el-option label="失败" :value="2" />
            <el-option label="已取消" :value="3" />
          </el-select>
        </el-form-item>
        <el-form-item label="时间范围">
          <el-date-picker
            v-model="dateRange"
            type="daterange"
            range-separator="至"
            start-placeholder="开始日期"
            end-placeholder="结束日期"
            value-format="YYYY-MM-DD"
          />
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
      <el-button @click="loadData">
        <el-icon><Refresh /></el-icon>
        刷新
      </el-button>
      <el-button type="danger" v-if="userStore.isAdmin" @click="handleCleanup">
        <el-icon><Delete /></el-icon>
        清理日志
      </el-button>
    </div>

    <!-- 日志列表 -->
    <el-card>
      <el-table
        :data="logList"
        v-loading="loading"
        stripe
        @row-click="handleViewDetail"
        :default-sort="{ prop: 'startTime', order: 'descending' }"
      >
        <el-table-column
          type="expand"
          width="50"
          fixed="left"
        >
          <template #default="props">
            <div class="expand-content">
              <div class="expand-section" v-if="props.row.message">
                <div class="expand-label">执行消息:</div>
                <div class="expand-value">{{ props.row.message }}</div>
              </div>
              <div class="expand-section" v-if="props.row.exceptionDetail">
                <div class="expand-label">异常详情:</div>
                <div class="expand-value exception">
                  <pre>{{ props.row.exceptionDetail }}</pre>
                </div>
              </div>
              <div class="expand-section" v-if="props.row.taskParamsSnapshot">
                <div class="expand-label">参数快照:</div>
                <div class="expand-value">
                  <pre>{{ props.row.taskParamsSnapshot }}</pre>
                </div>
              </div>
            </div>
          </template>
        </el-table-column>
        <el-table-column prop="taskName" label="任务名称" min-width="150" fixed="left" />
        <el-table-column prop="taskGroup" label="任务组" width="100" />
        <el-table-column prop="hostName" label="执行节点" width="120" />
        <el-table-column prop="instanceId" label="实例ID" width="180" show-overflow-tooltip />
        <el-table-column prop="executeStatus" label="状态" width="80">
          <template #default="scope">
            <el-tag :type="getStatusType(scope.row.executeStatus)" size="small">
              {{ getStatusName(scope.row.executeStatus) }}
            </el-tag>
          </template>
        </el-table-column>
        <el-table-column prop="retryCount" label="重试" width="60">
          <template #default="scope">
            <template v-if="scope.row.retryCount > 0">
              <el-tag type="warning" size="small">{{ scope.row.retryCount }}次</el-tag>
            </template>
            <span v-else class="text-muted">-</span>
          </template>
        </el-table-column>
        <el-table-column prop="startTime" label="开始时间" width="160">
          <template #default="scope">
            {{ formatTime(scope.row.startTime) }}
          </template>
        </el-table-column>
        <el-table-column prop="endTime" label="结束时间" width="160">
          <template #default="scope">
            {{ formatTime(scope.row.endTime) }}
          </template>
        </el-table-column>
        <el-table-column prop="elapsedMilliseconds" label="耗时" width="100">
          <template #default="scope">
            <span v-if="scope.row.elapsedMilliseconds != null">
              {{ (scope.row.elapsedMilliseconds / 1000).toFixed(3) }}s
            </span>
            <span v-else class="text-muted">-</span>
          </template>
        </el-table-column>
        <el-table-column prop="message" label="说明" min-width="200" show-overflow-tooltip />
      </el-table>

      <!-- 分页 -->
      <el-pagination
        v-model:current-page="pagination.pageIndex"
        v-model:page-size="pagination.pageSize"
        :page-sizes="[10, 20, 50, 100, 200]"
        :total="pagination.total"
        layout="total, sizes, prev, pager, next, jumper"
        @size-change="loadData"
        @current-change="loadData"
        class="pagination"
      />
    </el-card>

    <!-- 日志详情对话框 -->
    <el-dialog v-model="detailVisible" title="日志详情" width="800px">
      <el-descriptions :column="2" border>
        <el-descriptions-item label="任务ID">{{ detailData.taskId }}</el-descriptions-item>
        <el-descriptions-item label="任务名称">{{ detailData.taskName }}</el-descriptions-item>
        <el-descriptions-item label="任务组">{{ detailData.taskGroup }}</el-descriptions-item>
        <el-descriptions-item label="执行节点">{{ detailData.hostName || '-' }}</el-descriptions-item>
        <el-descriptions-item label="实例ID">{{ detailData.instanceId || '-' }}</el-descriptions-item>
        <el-descriptions-item label="Cron表达式">{{ detailData.cronExpression || '-' }}</el-descriptions-item>
        <el-descriptions-item label="状态">
          <el-tag :type="getStatusType(detailData.executeStatus)">
            {{ getStatusName(detailData.executeStatus) }}
          </el-tag>
        </el-descriptions-item>
        <el-descriptions-item label="重试次数">{{ detailData.retryCount || 0 }}次</el-descriptions-item>
        <el-descriptions-item label="开始时间">{{ formatTime(detailData.startTime) }}</el-descriptions-item>
        <el-descriptions-item label="结束时间">{{ formatTime(detailData.endTime) }}</el-descriptions-item>
        <el-descriptions-item label="执行耗时" :span="2">
          {{ detailData.elapsedMilliseconds != null ? (detailData.elapsedMilliseconds / 1000).toFixed(3) + '秒' : '-' }}
        </el-descriptions-item>
      </el-descriptions>

      <el-divider v-if="detailData.message" content-position="left">执行消息</el-divider>
      <div v-if="detailData.message" class="detail-message">
        {{ detailData.message }}
      </div>

      <el-divider v-if="detailData.exceptionDetail" content-position="left">异常详情</el-divider>
      <div v-if="detailData.exceptionDetail" class="detail-exception">
        <pre>{{ detailData.exceptionDetail }}</pre>
      </div>

      <el-divider v-if="detailData.taskParamsSnapshot" content-position="left">参数快照</el-divider>
      <div v-if="detailData.taskParamsSnapshot" class="detail-params">
        <pre>{{ detailData.taskParamsSnapshot }}</pre>
      </div>
    </el-dialog>
  </div>
</template>

<script setup>
import { ref, reactive, computed, onMounted } from 'vue'
import { useRoute } from 'vue-router'
import api from '@/utils/api'
import { useUserStore } from '@/stores/user'
import { ElMessage, ElMessageBox } from 'element-plus'
import dayjs from 'dayjs'

const route = useRoute()
const userStore = useUserStore()

const loading = ref(false)
const logList = ref([])
const dateRange = ref([])
const detailVisible = ref(false)
const detailData = ref({})

const searchForm = reactive({
  taskName: '',
  executeStatus: null,
  taskId: route.query.taskId || null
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
  const types = { 0: 'info', 1: 'success', 2: 'danger', 3: 'warning' }
  return types[status] || 'info'
}

const getStatusName = (status) => {
  const names = { 0: '执行中', 1: '成功', 2: '失败', 3: '已取消' }
  return names[status] || '未知'
}

const loadData = async () => {
  loading.value = true
  try {
    const params = {
      pageIndex: pagination.pageIndex,
      pageSize: pagination.pageSize,
      ...searchForm
    }

    // 处理日期范围
    if (dateRange.value && dateRange.value.length === 2) {
      params.startTime = dateRange.value[0]
      params.endTime = dateRange.value[1]
    }

    // 清除空值
    Object.keys(params).forEach(key => {
      if (params[key] === '' || params[key] === null || params[key] === undefined) {
        delete params[key]
      }
    })

    const response = await api.get('/api/tasklog/list', { params })
    if (response.data.success) {
      logList.value = response.data.data || []
      pagination.total = response.data.total
    }
  } catch (error) {
    console.error('加载日志列表失败:', error)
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
  searchForm.executeStatus = null
  dateRange.value = []
  pagination.pageIndex = 1
  loadData()
}

const handleViewDetail = async (row) => {
  try {
    const response = await api.get(`/api/tasklog/${row.id}`)
    if (response.data.success) {
      detailData.value = response.data.data
      detailVisible.value = true
    }
  } catch (error) {
    console.error('获取日志详情失败:', error)
  }
}

const handleCleanup = async () => {
  try {
    await ElMessageBox.prompt(
      '请输入要保留的日志天数（将删除此日期之前的日志）',
      '清理日志',
      {
        confirmButtonText: '确定',
        cancelButtonText: '取消',
        inputPattern: /^\d+$/,
        inputErrorMessage: '请输入有效的数字',
        inputValue: '30'
      }
    ).then(async ({ value }) => {
      const response = await api.delete('/api/tasklog/cleanup', { params: { days: parseInt(value) } })
      if (response.data.success) {
        ElMessage.success(`清理完成，删除了 ${response.data.data.deletedCount} 条记录`)
        loadData()
      }
    })
  } catch (error) {
    if (error !== 'cancel') {
      console.error('清理日志失败:', error)
    }
  }
}

onMounted(() => {
  loadData()
})
</script>

<style lang="scss" scoped>
.log-list {
  .search-card {
    margin-bottom: 20px;
  }

  .toolbar {
    margin-bottom: 20px;
  }

  .text-muted {
    color: #c0c4cc;
  }

  .expand-content {
    .expand-section {
      margin-bottom: 12px;

      &:last-child {
        margin-bottom: 0;
      }
    }

    .expand-label {
      font-size: 12px;
      color: #909399;
      margin-bottom: 4px;
    }

    .expand-value {
      padding: 8px 12px;
      background-color: #f5f7fa;
      border-radius: 4px;
      font-size: 13px;

      &.exception {
        background-color: #fef0f0;
        color: #f56c6c;
        max-height: 300px;
        overflow-y: auto;

        pre {
          white-space: pre-wrap;
          word-break: break-all;
          margin: 0;
        }
      }

      pre {
        margin: 0;
        font-family: 'Consolas', monospace;
      }
    }
  }

  .pagination {
    margin-top: 20px;
    display: flex;
    justify-content: flex-end;
  }

  .detail-message, .detail-params {
    padding: 12px;
    background-color: #f5f7fa;
    border-radius: 4px;
    font-size: 13px;
    white-space: pre-wrap;
    word-break: break-all;
  }

  .detail-exception {
    padding: 12px;
    background-color: #fef0f0;
    border-radius: 4px;
    color: #f56c6c;
    max-height: 400px;
    overflow-y: auto;

    pre {
      margin: 0;
      font-family: 'Consolas', monospace;
      white-space: pre-wrap;
      word-break: break-all;
    }
  }
}
</style>
