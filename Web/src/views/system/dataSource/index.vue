<template>
  <div class="data-source-container">
    <el-card class="box-card">
      <template #header>
        <div class="clearfix">
          <span>数据源管理</span>
          <el-button type="primary" @click="handleAdd" class="btn-add">
            <el-icon><Plus /></el-icon>
            新增数据源
          </el-button>
        </div>
      </template>
      <el-table v-loading="loading" :data="dataSourceList" style="width: 100%">
        <el-table-column prop="name" label="名称" min-width="120" show-overflow-tooltip />
        <el-table-column prop="dbType" label="数据库类型" min-width="100" show-overflow-tooltip />
        <el-table-column prop="connectionString" label="连接字符串" min-width="200" show-overflow-tooltip />
        <el-table-column prop="description" label="描述" min-width="150" show-overflow-tooltip />
        <el-table-column prop="status" label="状态" min-width="80">
          <template #default="scope">
            <el-tag :type="scope.row.status === '正常' ? 'success' : 'danger'">
              {{ scope.row.status }}
            </el-tag>
          </template>
        </el-table-column>
        <el-table-column prop="createTime" label="创建时间" min-width="150" show-overflow-tooltip />
        <el-table-column label="操作" min-width="140" fixed="right">
          <template #default="scope">
            <div style="display: flex; gap: 4px; flex-wrap: nowrap;">
              <el-button size="small" circle @click="handleTest(scope.row)" type="info" title="测试连接">
                <el-icon><View /></el-icon>
              </el-button>
              <el-button size="small" circle @click="handleEdit(scope.row)" type="primary" title="编辑">
                <el-icon><Edit /></el-icon>
              </el-button>
              <el-button size="small" circle @click="handleDelete(scope.row)" type="danger" title="删除">
                <el-icon><Delete /></el-icon>
              </el-button>
            </div>
          </template>
        </el-table-column>
      </el-table>
      <div class="pagination-container">
        <el-pagination
          v-model:current-page="queryParams.page"
          v-model:page-size="queryParams.pageSize"
          :page-sizes="[10, 20, 50, 100]"
          layout="total, sizes, prev, pager, next, jumper"
          :total="total"
          @size-change="handleSizeChange"
          @current-change="handleCurrentChange"
        />
      </div>
    </el-card>

    <!-- 新增/编辑对话框 -->
    <el-dialog
      v-model="dialogVisible"
      :title="dialogType === 'add' ? '新增数据源' : '编辑数据源'"
      width="500px"
    >
      <el-form :model="formData" :rules="rules" ref="formRef" label-width="100px">
        <el-form-item label="名称" prop="name">
          <el-input v-model="formData.name" placeholder="请输入数据源名称" />
        </el-form-item>
        <el-form-item label="数据库类型" prop="dbType">
          <el-select v-model="formData.dbType" placeholder="请选择数据库类型" @change="handleDbTypeChange">
            <el-option label="MySQL" value="MySQL" />
            <el-option label="SqlServer" value="SqlServer" />
            <el-option label="PostgreSQL" value="PostgreSQL" />
            <el-option label="Oracle" value="Oracle" />
            <el-option label="Sqlite" value="Sqlite" />
          </el-select>
        </el-form-item>
        <el-form-item label="连接字符串" prop="connectionString">
          <el-input
            v-model="formData.connectionString"
            type="textarea"
            :rows="3"
            placeholder="请输入数据库连接字符串"
          />
        </el-form-item>
        <el-form-item label="描述">
          <el-input
            v-model="formData.description"
            type="textarea"
            :rows="2"
            placeholder="请输入描述"
          />
        </el-form-item>
        <el-form-item label="状态" prop="status">
          <el-select v-model="formData.status" placeholder="请选择状态">
            <el-option label="正常" value="正常" />
            <el-option label="异常" value="异常" />
          </el-select>
        </el-form-item>
        <el-form-item>
          <el-button :type="testConnectionSuccess ? 'success' : 'info'" @click="handleTestConnection">测试连接</el-button>
        </el-form-item>
      </el-form>
      <template #footer>
        <span class="dialog-footer">
          <el-button @click="dialogVisible = false">取消</el-button>
          <el-button type="primary" @click="handleSubmit" :loading="submitLoading">
            确定
          </el-button>
        </span>
      </template>
    </el-dialog>

    <!-- 测试连接对话框 -->
    <el-dialog
      v-model="testDialogVisible"
      title="测试连接"
      width="400px"
    >
      <div class="test-connection-content">
        <p v-if="testProgress < 100">正在测试连接...</p>
        <el-progress :percentage="testProgress" :status="testStatus" v-if="testProgress < 100" />
        <div v-else class="test-result" :class="testSuccess ? 'success' : 'error'">
          {{ testSuccess ? '✓' : '✗' }} {{ testMessage }}
        </div>
      </div>
      <template #footer>
        <span class="dialog-footer">
          <el-button @click="testDialogVisible = false">关闭</el-button>
        </span>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import { ref, reactive, computed, onMounted } from 'vue';
import { ElMessage, ElMessageBox } from 'element-plus';
import { Plus, Edit, Delete, View } from '@element-plus/icons-vue';
import { getAPI } from '/@/utils/axios-utils';
import { DataSourceApi } from '/@/api-services/apis/sys-data-source-api';

// 表格数据
const dataSourceList = ref<any[]>([]);
const loading = ref(false);
const total = ref(0);

// 分页参数
const queryParams = reactive({
  page: 1,
  pageSize: 10
});

// 对话框
const dialogVisible = ref(false);
const dialogType = ref('add');
const formRef = ref();
const submitLoading = ref(false);

// 表单数据
const formData = reactive({
  id: '',
  name: '',
  dbType: 'MySQL',
  connectionString: '',
  description: '',
  status: '正常'
});

// 表单验证规则
const rules = reactive({
  name: [{ required: true, message: '请输入数据源名称', trigger: 'blur' }],
  dbType: [{ required: true, message: '请选择数据库类型', trigger: 'change' }],
  connectionString: [{ required: true, message: '请输入连接字符串', trigger: 'blur' }],
  status: [{ required: true, message: '请选择状态', trigger: 'change' }]
});

// 测试连接
const testDialogVisible = ref(false);
const testProgress = ref(0);
const testStatus = ref('');
const testSuccess = ref(false);
const testMessage = ref('');
const testConnectionSuccess = ref(false);

// 加载数据源列表
const loadDataSourceList = async () => {
  loading.value = true;
  try {
    const res = await getAPI(DataSourceApi).apiSysDataSourcePagePost(queryParams);
    dataSourceList.value = res.data.result?.items ?? [];
    total.value = res.data.result?.total ?? 0;
  } catch (error) {
    ElMessage.error('获取数据源列表失败');
  } finally {
    loading.value = false;
  }
};

// 分页
const handleSizeChange = (size: number) => {
  queryParams.pageSize = size;
  loadDataSourceList();
};

const handleCurrentChange = (current: number) => {
  queryParams.page = current;
  loadDataSourceList();
};

// 新增
const handleAdd = () => {
  dialogType.value = 'add';
  Object.assign(formData, {
    id: '',
    name: '',
    dbType: 'MySQL',
    connectionString: '',
    description: '',
    status: '正常'
  });
  dialogVisible.value = true;
};

// 编辑
const handleEdit = (row: any) => {
  dialogType.value = 'edit';
  Object.assign(formData, row);
  dialogVisible.value = true;
};

// 删除
const handleDelete = (row: any) => {
  ElMessageBox.confirm(
    `确定要删除数据源「${row.name}」吗？`,
    '警告',
    {
      confirmButtonText: '确定',
      cancelButtonText: '取消',
      type: 'warning'
    }
  ).then(async () => {
    try {
      await getAPI(DataSourceApi).apiSysDataSourceDeleteDelete({ id: row.id });
      ElMessage.success('删除成功');
      loadDataSourceList();
    } catch (error) {
      ElMessage.error('删除失败');
    }
  }).catch(() => {
    // 取消删除
  });
};

// 测试连接
const handleTest = async (row: any) => {
  testDialogVisible.value = true;
  testProgress.value = 100;
  testStatus.value = '';
  testSuccess.value = false;
  testMessage.value = '正在测试连接...';

  try {
    const res = await getAPI(DataSourceApi).apiSysDataSourceTestConnectionPost({
      dbType: row.dbType,
      connectionString: row.connectionString
    });
    testSuccess.value = res.data.result.success;
    testMessage.value = res.data.result.message;
  } catch (error) {
    console.error('测试连接失败:', error);
    testSuccess.value = false;
    testMessage.value = '测试连接失败';
  }
};

// 提交表单
const handleSubmit = async () => {
  if (!formRef.value) return;
  
  await formRef.value.validate(async (valid: boolean) => {
    if (valid) {
      submitLoading.value = true;
      
      try {
        if (dialogType.value === 'add') {
          // 新增
          await getAPI(DataSourceApi).apiSysDataSourceAddPost(formData);
          ElMessage.success('新增成功');
        } else {
          // 编辑
          await getAPI(DataSourceApi).apiSysDataSourceUpdatePut(formData);
          ElMessage.success('编辑成功');
        }
        
        dialogVisible.value = false;
        loadDataSourceList();
      } catch (error) {
        ElMessage.error('操作失败');
      } finally {
        submitLoading.value = false;
      }
    }
  });
};

// 数据库类型变化事件
const handleDbTypeChange = (dbType: string) => {
  // 根据数据库类型生成连接字符串示例
  switch (dbType) {
    case 'MySQL':
      formData.connectionString = 'Server=localhost;Database=test;Uid=root;Pwd=123456;';
      break;
    case 'SqlServer':
      formData.connectionString = 'Server=localhost;Database=test;User Id=sa;Password=123456;';
      break;
    case 'PostgreSQL':
      formData.connectionString = 'Host=localhost;Port=5432;Database=test;Username=postgres;Password=123456;';
      break;
    case 'Oracle':
      formData.connectionString = 'Data Source=(DESCRIPTION=(ADDRESS=(PROTOCOL=TCP)(HOST=localhost)(PORT=1521))(CONNECT_DATA=(SERVICE_NAME=ORCL)));User Id=system;Password=123456;';
      break;
    case 'Sqlite':
      formData.connectionString = 'DataSource=test.db';
      break;
    default:
      formData.connectionString = '';
  }
};

// 测试连接
const handleTestConnection = async () => {
  if (!formData.dbType || !formData.connectionString) {
    ElMessage.warning('请选择数据库类型并填写连接字符串');
    return;
  }
  
  testDialogVisible.value = true;
  testProgress.value = 100;
  testStatus.value = '';
  testSuccess.value = false;
  testMessage.value = '正在测试连接...';

  try {
    console.log('测试连接请求参数:', { dbType: 'Oracle', connectionString: formData.connectionString });
    const res = await getAPI(DataSourceApi).apiSysDataSourceTestConnectionPost({
      dbType: 'Oracle',
      connectionString: formData.connectionString
    });
    testSuccess.value = res.data.result.success;
    testMessage.value = res.data.result.message;
    testConnectionSuccess.value = res.data.result.success;
  } catch (error) {
    console.error('测试连接失败:', error);
    testSuccess.value = false;
    testMessage.value = '测试连接失败';
    testConnectionSuccess.value = false;
  }
};

// 初始化
onMounted(() => {
  loadDataSourceList();
});
</script>

<style scoped>
.data-source-container {
  padding: 20px;
}

.box-card {
  margin-bottom: 20px;
}

.clearfix {
  display: flex;
  justify-content: space-between;
  align-items: center;
}

.btn-add {
  margin-top: 0;
}

.pagination-container {
  margin-top: 20px;
  display: flex;
  justify-content: flex-end;
}

.test-connection-content {
  padding: 20px 0;
}

.test-result {
  margin-top: 20px;
  padding: 10px;
  border-radius: 4px;
  display: flex;
  align-items: center;
  gap: 10px;
}

.test-result.success {
  background-color: #f0f9eb;
  color: #67c23a;
  border: 1px solid #e1f3d8;
}

.test-result.error {
  background-color: #fef0f0;
  color: #f56c6c;
  border: 1px solid #fbc4c4;
}
</style>